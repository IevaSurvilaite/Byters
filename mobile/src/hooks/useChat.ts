import { useCallback, useRef, useState } from "react";
import type { ConversationRef } from "../api";
import type { PublicUser } from "../api/types";
import { useApi, useRealtime } from "../auth/AuthContext";
import { lastSentSeq, type ChatItem } from "./chatState";
import { useLiveMessages } from "./useLiveMessages";
import { useMessageHistory } from "./useMessageHistory";
import { useMessageSending } from "./useMessageSending";

export function useChat(conversation: ConversationRef, currentUser: PublicUser) {
  const api = useApi();
  const realtime = useRealtime();
  const [items, setItems] = useState<ChatItem[]>([]);
  const itemsRef = useRef(items);
  itemsRef.current = items;

  const getLastSeq = useCallback(() => lastSentSeq(itemsRef.current), []);
  const history = useMessageHistory(api, conversation, setItems);
  const { send: sendAs, retry } = useMessageSending(api, conversation, setItems);
  useLiveMessages({ api, realtime, conversation, setItems, getLastSeq });

  const send = useCallback((draft: string) => sendAs(draft, currentUser), [sendAs, currentUser]);

  return { items, ...history, send, retry };
}
