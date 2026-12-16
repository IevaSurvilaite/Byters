import { useCallback, useRef, type Dispatch, type SetStateAction } from "react";
import { randomUUID } from "expo-crypto";
import type { ChatApi, ConversationRef } from "../api";
import { ApiError } from "../api/apiError";
import { getErrorMessage } from "../api/errors";
import type { ErrorCode, PickedFile, PublicUser } from "../api/types";
import { appConfig } from "../config";
import {
  mergeSent,
  pendingItem,
  removePending,
  setPendingStatus,
  type ChatItem,
  type DeliveryFailure,
} from "./chatState";

type SetItems = Dispatch<SetStateAction<ChatItem[]>>;

/** The server refused the message itself; sending it again would fail the same way. */
const FINAL_ERRORS: ErrorCode[] = ["FILE_TOO_LARGE", "UNSUPPORTED_FILE_TYPE", "VALIDATION_ERROR"];

function toFailure(error: unknown): DeliveryFailure | undefined {
  if (!(error instanceof ApiError)) return undefined;
  // 413 / 415 can also come without a body (e.g. from a proxy), so the status counts too.
  const final = (error.code && FINAL_ERRORS.includes(error.code)) || error.status === 413 || error.status === 415;
  if (final) {
    return { message: getErrorMessage(error), retryable: false };
  }
  return undefined;
}

/**
 * The message shows at once as "sending". A retry reuses the same client_message_id,
 * so the server never saves it twice (NFR-4.4).
 */
export function useMessageSending(api: ChatApi, conversation: ConversationRef, setItems: SetItems) {
  // The picked file is kept until the message is delivered, so a retry can upload it again.
  const files = useRef(new Map<string, PickedFile>());

  const deliver = useCallback(
    async (clientMessageId: string, content: string) => {
      const file = files.current.get(clientMessageId);
      try {
        const message = await api.sendMessage(conversation, {
          client_message_id: clientMessageId,
          content,
          file,
        });
        files.current.delete(clientMessageId);
        setItems((current) => mergeSent(current, [message]));
      } catch (error) {
        setItems((current) => setPendingStatus(current, clientMessageId, "failed", toFailure(error)));
      }
    },
    [api, conversation, setItems],
  );

  const send = useCallback(
    (draft: string, sender: PublicUser, file?: PickedFile) => {
      // FR-4.1: no empty or whitespace-only messages, at most 4000 characters.
      // A file may go without text.
      const content = draft.trim();
      if ((!content && !file) || content.length > appConfig.messageMaxLength) {
        return false;
      }

      const clientMessageId = randomUUID();
      if (file) files.current.set(clientMessageId, file);
      setItems((current) => [...current, pendingItem(clientMessageId, content, sender, file)]);
      void deliver(clientMessageId, content);
      return true;
    },
    [deliver, setItems],
  );

  const retry = useCallback(
    (item: ChatItem) => {
      if (item.status !== "failed" || item.failure?.retryable === false) return;
      const clientMessageId = item.message.client_message_id;
      setItems((current) => setPendingStatus(current, clientMessageId, "sending"));
      void deliver(clientMessageId, item.message.content ?? "");
    },
    [deliver, setItems],
  );

  /** Removes a message that cannot be sent, e.g. with a file the server refused. */
  const dismiss = useCallback(
    (item: ChatItem) => {
      if (item.status !== "failed") return;
      const clientMessageId = item.message.client_message_id;
      files.current.delete(clientMessageId);
      setItems((current) => removePending(current, clientMessageId));
    },
    [setItems],
  );

  return { send, retry, dismiss };
}
