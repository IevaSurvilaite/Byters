import { useCallback, useEffect, useRef, useState } from "react";
import { ApiError } from "../api/apiError";
import { getErrorMessage } from "../api/errors";
import type { Conversation } from "../api/types";
import { useApi, useRealtime } from "../auth/AuthContext";

export type LoadMode = "initial" | "refresh" | "silent";

/**
 * A 404 without an API error code means the route itself does not exist yet
 * (the conversation list is not merged on the server), not that something failed.
 */
function isMissingEndpoint(error: unknown): boolean {
  return error instanceof ApiError && error.status === 404 && !error.code;
}

/** The server already returns the list sorted by last message, newest first (FR-2.4). */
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
        setConversations(page.items);
        setError(undefined);
      } catch (loadError) {
        if (!isMounted.current) return;
        if (isMissingEndpoint(loadError)) {
          // Show the calm empty state instead of an error until the server has the list.
          setConversations([]);
          setError(undefined);
        } else {
          setError(getErrorMessage(loadError));
        }
      } finally {
        if (isMounted.current) {
          setIsLoading(false);
          setIsRefreshing(false);
        }
      }
    },
    [api],
  );

  // The hub sends no conversation events yet, so reload after a dropped connection.
  useEffect(() => realtime.onReconnected(() => void load("silent")), [realtime, load]);

  return { conversations, isLoading, isRefreshing, error, load };
}
