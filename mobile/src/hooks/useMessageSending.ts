import { useCallback, type Dispatch, type SetStateAction } from "react";
import { randomUUID } from "expo-crypto";
import type { ChatApi, ConversationRef } from "../api";
import type { PublicUser } from "../api/types";
import { appConfig } from "../config";
import { mergeSent, pendingItem, setPendingStatus, type ChatItem } from "./chatState";

type SetItems = Dispatch<SetStateAction<ChatItem[]>>;

export function useMessageSending(
  api: ChatApi,
  conversation: ConversationRef,
  setItems: SetItems,
) {
  const deliver = useCallback(
    async (clientMessageId: string, content: string) => {
      try {
        const message = await api.sendMessage(conversation, {
          client_message_id: clientMessageId,
          content,
        });
        setItems((current) => mergeSent(current, [message]));
      } catch {
        setItems((current) => setPendingStatus(current, clientMessageId, "failed"));
      }
    },
    [api, conversation, setItems],
  );

  const send = useCallback(
    (draft: string, sender: PublicUser) => {
      const content = draft.trim();
      if (!content || content.length > appConfig.messageMaxLength) {
        return false;
      }

      const clientMessageId = randomUUID();
      setItems((current) => [...current, pendingItem(clientMessageId, content, sender)]);
      void deliver(clientMessageId, content);
      return true;
    },
    [deliver, setItems],
  );

  const retry = useCallback(
    (item: ChatItem) => {
      const clientMessageId = item.message.client_message_id;
      if (item.status !== "failed" || !clientMessageId) return;

      setItems((current) => setPendingStatus(current, clientMessageId, "sending"));
      void deliver(clientMessageId, item.message.content ?? "");
    },
    [deliver, setItems],
  );

  return { send, retry };
}
