import { useEffect, useState } from "react";
import { getErrorMessage } from "../api/errors";
import type { PublicUser } from "../api/types";
import { useApi } from "../auth/AuthContext";

const SEARCH_DELAY_MS = 300;

/** FR-2.1: searches by display name or email while typing; waits for a pause before asking the server. */
export function useUserSearch(currentUserId: number | undefined) {
  const api = useApi();
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<PublicUser[]>([]);
  const [isSearching, setIsSearching] = useState(false);
  const [error, setError] = useState<string>();

  useEffect(() => {
    const trimmed = query.trim();
    if (!trimmed) {
      setResults([]);
      setError(undefined);
      setIsSearching(false);
      return;
    }

    let cancelled = false;
    setIsSearching(true);
    const timer = setTimeout(() => {
      api
        .searchUsers(trimmed)
        .then((page) => {
          if (cancelled) return;
          // You cannot start a conversation with yourself (FR-2.1).
          setResults(page.items.filter((user) => user.id !== currentUserId));
          setError(undefined);
        })
        .catch((searchError) => {
          if (!cancelled) setError(getErrorMessage(searchError));
        })
        .finally(() => {
          if (!cancelled) setIsSearching(false);
        });
    }, SEARCH_DELAY_MS);

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [api, query, currentUserId]);

  return { query, setQuery, results, isSearching, error };
}
