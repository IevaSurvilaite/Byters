import { useCallback, useRef, useState } from "react";
import type { ConversationRef } from "../api";
import { getErrorMessage } from "../api/errors";
import type { ChatMessage, FileAttachment, PickedFile, PublicUser } from "../api/types";
import { useApi, useRealtime } from "../auth/AuthContext";
import { appConfig } from "../config";
import { text } from "../translations";
import { lastSentSeq, mergeSent, type ChatItem } from "./chatState";
import { useLiveMessages } from "./useLiveMessages";
import { useMessageHistory } from "./useMessageHistory";
import { useMessageSending } from "./useMessageSending";

/** Everything one chat screen needs: history, sending, live updates, edit and delete. */
export function useChat(conversation: ConversationRef, currentUser: PublicUser) {
  const api = useApi();
  const realtime = useRealtime();
  const [items, setItems] = useState<ChatItem[]>([]);
  const [actionError, setActionError] = useState<string>();
  const itemsRef = useRef(items);
  itemsRef.current = items;

  const getLastSeq = useCallback(() => lastSentSeq(itemsRef.current), []);
  const history = useMessageHistory(api, conversation, setItems);
  const { send: sendAs, retry, dismiss } = useMessageSending(api, conversation, setItems);
  useLiveMessages({ api, realtime, conversation, setItems, getLastSeq });

  const send = useCallback(
    (draft: string, file?: PickedFile) => {
      setActionError(undefined);
      return sendAs(draft, currentUser, file);
    },
    [sendAs, currentUser],
  );

  /** Downloads the file and opens it; a failure shows under the messages. */
  const openAttachment = useCallback(
    async (attachment: FileAttachment) => {
      setActionError(undefined);
      try {
        await api.openAttachment(attachment);
      } catch (error) {
        setActionError(`${text.chat.attachmentFailed}. ${getErrorMessage(error)}`);
      }
    },
    [api],
  );

  /** FR-4.3: the author edits their own message; the server marks it as edited. */
  const edit = useCallback(
    async (message: ChatMessage, draft: string) => {
      const content = draft.trim();
      if (!content || content.length > appConfig.messageMaxLength) return false;
      if (content === message.content) return true;

      setActionError(undefined);
      try {
        const updated = await api.editMessage(message.id, content);
        setItems((current) => mergeSent(current, [updated]));
        return true;
      } catch (error) {
        setActionError(getErrorMessage(error));
        return false;
      }
    },
    [api],
  );

  /** FR-4.3: the message stays in the history as "Žinutė ištrinta". */
  const remove = useCallback(
    async (message: ChatMessage) => {
      setActionError(undefined);
      try {
        await api.deleteMessage(message.id);
        const deleted: ChatMessage = {
          ...message,
          content: null,
          is_deleted: true,
          deleted_at: new Date().toISOString(),
        };
        setItems((current) => mergeSent(current, [deleted]));
      } catch (error) {
        setActionError(getErrorMessage(error));
      }
    },
    [api],
  );

  return { items, ...history, send, retry, dismiss, edit, remove, openAttachment, actionError };
}
