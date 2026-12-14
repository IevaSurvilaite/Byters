import { useCallback, useEffect, useRef, useState } from "react";
import { getErrorMessage } from "../api/errors";
import type { Channel, ChannelMember } from "../api/types";
import { useApi } from "../auth/AuthContext";

export type ChannelAction = "join" | "leave" | `remove:${number}` | `transfer:${number}`;

/** One channel with its members; members are only loaded for channel members (FR-3.2). */
export function useChannelDetails(channelId: number) {
  const api = useApi();
  const [channel, setChannel] = useState<Channel>();
  const [members, setMembers] = useState<ChannelMember[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string>();
  const [actionError, setActionError] = useState<string>();
  const [pendingAction, setPendingAction] = useState<ChannelAction>();
  const isMounted = useRef(true);

  useEffect(() => {
    isMounted.current = true;
    return () => {
      isMounted.current = false;
    };
  }, []);

  const load = useCallback(async () => {
    setIsLoading(true);
    try {
      const loaded = await api.getChannel(channelId);
      const loadedMembers = loaded.is_member ? await api.listChannelMembers(channelId) : [];
      if (!isMounted.current) return;
      setChannel(loaded);
      setMembers(loadedMembers);
      setLoadError(undefined);
    } catch (error) {
      if (isMounted.current) setLoadError(getErrorMessage(error));
    } finally {
      if (isMounted.current) setIsLoading(false);
    }
  }, [api, channelId]);

  const run = useCallback(
    async (action: ChannelAction, operation: () => Promise<unknown>): Promise<boolean> => {
      setPendingAction(action);
      setActionError(undefined);
      try {
        await operation();
        return true;
      } catch (error) {
        if (isMounted.current) setActionError(getErrorMessage(error));
        return false;
      } finally {
        if (isMounted.current) setPendingAction(undefined);
      }
    },
    [],
  );

  const join = useCallback(async () => {
    if (await run("join", () => api.joinChannel(channelId))) await load();
  }, [api, channelId, load, run]);

  const leave = useCallback(
    () => run("leave", () => api.leaveChannel(channelId)),
    [api, channelId, run],
  );

  const removeMember = useCallback(
    async (userId: number) => {
      if (await run(`remove:${userId}`, () => api.removeChannelMember(channelId, userId))) await load();
    },
    [api, channelId, load, run],
  );

  /** FR-3.6: after the transfer the current user is a regular member and may leave. */
  const transferOwnership = useCallback(
    async (userId: number) => {
      if (await run(`transfer:${userId}`, () => api.transferChannelOwnership(channelId, userId))) await load();
    },
    [api, channelId, load, run],
  );

  return {
    channel,
    members,
    isLoading,
    loadError,
    actionError,
    pendingAction,
    load,
    join,
    leave,
    removeMember,
    transferOwnership,
  };
}
