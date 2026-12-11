import { useEffect, type Dispatch, type SetStateAction } from "react";
import type { ChatApi, ConversationRef } from "../api";
import type { Message } from "../api/types";
import type { RealtimeClient } from "../realtime/realtimeClient";
import { belongsTo, mergeSent, type ChatItem } from "./chatState";

interface LiveMessagesOptions {
  api: ChatApi;
  realtime: RealtimeClient;
  conversation: ConversationRef;
  setItems: Dispatch<SetStateAction<ChatItem[]>>;
  getLastSeq: () => number;
}

async function fetchMissed(
  api: ChatApi,
  conversation: ConversationRef,
  afterSeq: number,
): Promise<Message[]> {
  const missed: Message[] = [];
  let cursor: number | null = afterSeq;
  while (cursor !== null) {
    const page = await api.getMessages(conversation, { after_seq: cursor });
    missed.push(...page.items);
    cursor = page.has_newer ? page.next_after_seq ?? null : null;
  }
  return missed;
}

export function useLiveMessages(options: LiveMessagesOptions) {
  const { api, realtime, conversation, setItems, getLastSeq } = options;

  useEffect(() => {
    const apply = (message: Message) => {
      if (belongsTo(message, conversation)) {
        setItems((current) => mergeSent(current, [message]));
      }
    };
    const catchUp = () => {
      fetchMissed(api, conversation, getLastSeq())
        .then((missed) => setItems((current) => mergeSent(current, missed)))
        .catch(() => undefined);
    };

    const subscriptions = [
      realtime.on("MessageCreated", apply),
      realtime.on("MessageUpdated", apply),
      realtime.on("MessageDeleted", apply),
      realtime.onReconnected(catchUp),
    ];
    return () => subscriptions.forEach((unsubscribe) => unsubscribe());
  }, [api, realtime, conversation, setItems, getLastSeq]);
}
