import { useCallback, useEffect, useRef, useState } from "react";
import { api } from "../api";
import { getErrorMessage } from "../api/errors";
import type { Conversation } from "../api/types";
import { sortConversations } from "../utils/format";

type LoadMode = "initial" | "refresh" | "silent";

export function useConversations() {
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

  const load = useCallback(async (mode: LoadMode) => {
    if (mode === "initial") {
      setIsLoading(true);
    } else if (mode === "refresh") {
      setIsRefreshing(true);
    }

    try {
      const page = await api.getConversations();
      if (!isMounted.current) {
        return;
      }
      setConversations(sortConversations(page.items));
      setError(undefined);
    } catch (loadError) {
      if (isMounted.current) {
        setError(getErrorMessage(loadError));
      }
    } finally {
      if (isMounted.current) {
        setIsLoading(false);
        setIsRefreshing(false);
      }
    }
  }, []);

  return {
    conversations,
    isLoading,
    isRefreshing,
    error,
    load,
  };
}
