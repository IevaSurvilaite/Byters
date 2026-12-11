import { useCallback, useEffect, useRef, useState } from "react";
import { getErrorMessage } from "../api/errors";
import type { Conversation } from "../api/types";
import { useApi, useRealtime } from "../auth/AuthContext";
import { conversationKey, sortConversations } from "../formatting/format";

export type LoadMode = "initial" | "refresh" | "silent";

export function upsertConversation(items: Conversation[], incoming: Conversation): Conversation[] {
  const key = conversationKey(incoming);
  const others = items.filter((item) => conversationKey(item) !== key);
  return sortConversations([...others, incoming]);
}

export function useConversations() {
  const api = useApi();
  const realtime = useRealtime();
  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [error, setError] = useState<string>();
  const isMounted = useRef(true);

  useEffect(() => {
    isMounted.current = true;
    return () => {
      isMounted.current = false;
    };
  }, []);

  const load = useCallback(
    async (mode: LoadMode) => {
      setIsLoading(mode === "initial");
      setIsRefreshing(mode === "refresh");
      try {
        const page = await api.getConversations();
        if (!isMounted.current) return;
        setConversations(sortConversations(page.items));
        setError(undefined);
      } catch (loadError) {
        if (isMounted.current) setError(getErrorMessage(loadError));
      } finally {
        if (isMounted.current) {
          setIsLoading(false);
          setIsRefreshing(false);
        }
      }
    },
    [api],
  );

  useEffect(() => {
    const upsert = (conversation: Conversation) =>
      setConversations((current) => upsertConversation(current, conversation));
    const subscriptions = [
      realtime.on("ConversationCreated", upsert),
      realtime.on("ConversationUpdated", upsert),
      realtime.onReconnected(() => void load("silent")),
    ];
    return () => subscriptions.forEach((unsubscribe) => unsubscribe());
  }, [realtime, load]);

  return { conversations, isLoading, isRefreshing, error, load };
}
