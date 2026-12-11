import { useCallback, useEffect, useRef, useState } from "react";
import { randomUUID } from "expo-crypto";
import { api, type ConversationRef } from "../api";
import { getErrorMessage } from "../api/errors";
import type { PublicUser } from "../api/types";
import { mergeSent, pendingItem, setPendingStatus, type ChatItem } from "./chatState";

export const MESSAGE_MAX_LENGTH = 4000;

export function useChat(conversation: ConversationRef, currentUser: PublicUser) {
  const [items, setItems] = useState<ChatItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string>();
  const [hasOlder, setHasOlder] = useState(false);
  const [isLoadingOlder, setIsLoadingOlder] = useState(false);
  const [olderError, setOlderError] = useState<string>();

  const nextBeforeSeq = useRef<number | null>(null);
  const isMounted = useRef(true);
  const loadingOlderRef = useRef(false);

  useEffect(() => {
    isMounted.current = true;
    return () => {
      isMounted.current = false;
    };
  }, []);

  const loadInitial = useCallback(async () => {
    setIsLoading(true);
    setLoadError(undefined);

    try {
      const page = await api.getMessages(conversation);
      if (!isMounted.current) {
        return;
      }
      setItems((current) => mergeSent(current, page.items));
      setHasOlder(Boolean(page.has_older));
      nextBeforeSeq.current = page.next_before_seq ?? null;
    } catch (error) {
      if (isMounted.current) {
        setLoadError(getErrorMessage(error));
      }
    } finally {
      if (isMounted.current) {
        setIsLoading(false);
      }
    }
  }, [conversation]);

  useEffect(() => {
    void loadInitial();
  }, [loadInitial]);

  const loadOlder = useCallback(async () => {
    if (loadingOlderRef.current || !hasOlder || nextBeforeSeq.current === null) {
      return;
    }

    loadingOlderRef.current = true;
    setIsLoadingOlder(true);
    setOlderError(undefined);

    try {
      const page = await api.getMessages(conversation, {
        before_seq: nextBeforeSeq.current,
      });
      if (!isMounted.current) {
        return;
      }
      setItems((current) => mergeSent(current, page.items));
      setHasOlder(Boolean(page.has_older));
      nextBeforeSeq.current = page.next_before_seq ?? null;
    } catch (error) {
      if (isMounted.current) {
        setOlderError(getErrorMessage(error));
      }
    } finally {
      loadingOlderRef.current = false;
      if (isMounted.current) {
        setIsLoadingOlder(false);
      }
    }
  }, [conversation, hasOlder]);

  const deliver = useCallback(
    async (clientMessageId: string, content: string) => {
      try {
        const message = await api.sendMessage(conversation, {
          client_message_id: clientMessageId,
          content,
        });
        if (isMounted.current) {
          setItems((current) => mergeSent(current, [message]));
        }
      } catch {
        if (isMounted.current) {
          setItems((current) => setPendingStatus(current, clientMessageId, "failed"));
        }
      }
    },
    [conversation],
  );

  const send = useCallback(
    (text: string) => {
      const content = text.trim();
      if (!content || content.length > MESSAGE_MAX_LENGTH) {
        return false;
      }

      const clientMessageId = randomUUID();
      setItems((current) => [...current, pendingItem(clientMessageId, content, currentUser)]);
      void deliver(clientMessageId, content);
      return true;
    },
    [currentUser, deliver],
  );

  const retry = useCallback(
    (item: ChatItem) => {
      const clientMessageId = item.message.client_message_id;
      if (item.status !== "failed" || !clientMessageId) {
        return;
      }

      setItems((current) => setPendingStatus(current, clientMessageId, "sending"));
      void deliver(clientMessageId, item.message.content ?? "");
    },
    [deliver],
  );

  return {
    items,
    isLoading,
    loadError,
    hasOlder,
    isLoadingOlder,
    olderError,
    loadInitial,
    loadOlder,
    send,
    retry,
  };
}
