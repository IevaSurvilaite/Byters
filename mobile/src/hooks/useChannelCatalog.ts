import { useCallback, useEffect, useRef, useState } from "react";
import { getErrorMessage } from "../api/errors";
import type { Channel } from "../api/types";
import { useApi } from "../auth/AuthContext";

export type CatalogLoadMode = "initial" | "refresh" | "silent";

/** Public channel catalog (FR-3.2) with paging and joining from the list. */
export function useChannelCatalog() {
  const api = useApi();
  const [channels, setChannels] = useState<Channel[]>([]);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [isLoadingMore, setIsLoadingMore] = useState(false);
  const [joiningId, setJoiningId] = useState<number>();
  const [error, setError] = useState<string>();
  const isMounted = useRef(true);

  useEffect(() => {
    isMounted.current = true;
    return () => {
      isMounted.current = false;
    };
  }, []);

  const load = useCallback(
    async (mode: CatalogLoadMode) => {
      setIsLoading(mode === "initial");
      setIsRefreshing(mode === "refresh");
      try {
        const page = await api.listChannels();
        if (!isMounted.current) return;
        setChannels(page.items);
        setNextCursor(page.next_cursor);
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

  const loadMore = useCallback(async () => {
    if (!nextCursor || isLoadingMore) return;
    setIsLoadingMore(true);
    try {
      const page = await api.listChannels(nextCursor);
      if (!isMounted.current) return;
      setChannels((current) => [...current, ...page.items]);
      setNextCursor(page.next_cursor);
    } catch (loadError) {
      if (isMounted.current) setError(getErrorMessage(loadError));
    } finally {
      if (isMounted.current) setIsLoadingMore(false);
    }
  }, [api, nextCursor, isLoadingMore]);

  const join = useCallback(
    async (channelId: number) => {
      setJoiningId(channelId);
      setError(undefined);
      try {
        await api.joinChannel(channelId);
        // The join response is the membership, not the channel, so read the new member count.
        const updated = await api.getChannel(channelId);
        if (!isMounted.current) return;
        setChannels((current) => current.map((item) => (item.id === channelId ? updated : item)));
      } catch (joinError) {
        if (isMounted.current) setError(getErrorMessage(joinError));
      } finally {
        if (isMounted.current) setJoiningId(undefined);
      }
    },
    [api],
  );

  return { channels, isLoading, isRefreshing, isLoadingMore, joiningId, error, load, loadMore, join };
}
