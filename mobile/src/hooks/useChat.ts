import { useCallback, useState } from "react";
import type { ConversationRef } from "../api";
import type { PublicUser } from "../api/types";
import { useApi } from "../auth/AuthContext";
import type { ChatItem } from "./chatState";
import { useMessageHistory } from "./useMessageHistory";
import { useMessageSending } from "./useMessageSending";

export function useChat(conversation: ConversationRef, currentUser: PublicUser) {
  const api = useApi();
  const [items, setItems] = useState<ChatItem[]>([]);
  const history = useMessageHistory(api, conversation, setItems);
  const { send: sendAs, retry } = useMessageSending(api, conversation, setItems);

  const send = useCallback((draft: string) => sendAs(draft, currentUser), [sendAs, currentUser]);

  return { items, ...history, send, retry };
}
