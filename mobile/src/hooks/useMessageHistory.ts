import { useCallback, useEffect, useRef, useState, type Dispatch, type SetStateAction } from "react";
import type { ChatApi, ConversationRef } from "../api";
import { getErrorMessage } from "../api/errors";
import type { MessagePage } from "../api/types";
import { mergeSent, type ChatItem } from "./chatState";

type SetItems = Dispatch<SetStateAction<ChatItem[]>>;

/** FR-4.2: opens with the 30 newest messages and loads older pages while scrolling up. */
export function useMessageHistory(api: ChatApi, conversation: ConversationRef, setItems: SetItems) {
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string>();
  const [hasOlder, setHasOlder] = useState(false);
  const [isLoadingOlder, setIsLoadingOlder] = useState(false);
  const [olderError, setOlderError] = useState<string>();
  const nextBeforeSeq = useRef<number | null>(null);
  const loadingOlder = useRef(false);

  const applyPage = useCallback(
    (page: MessagePage) => {
      setItems((current) => mergeSent(current, page.items));
      setHasOlder(page.has_older);
      nextBeforeSeq.current = page.next_before_seq;
    },
    [setItems],
  );

  const loadInitial = useCallback(async () => {
    setIsLoading(true);
    setLoadError(undefined);
    try {
      applyPage(await api.getMessages(conversation));
    } catch (error) {
      setLoadError(getErrorMessage(error));
    } finally {
      setIsLoading(false);
    }
  }, [api, conversation, applyPage]);

  const loadOlder = useCallback(async () => {
    const before = nextBeforeSeq.current;
    if (loadingOlder.current || before === null) return;

    loadingOlder.current = true;
    setIsLoadingOlder(true);
    setOlderError(undefined);
    try {
      applyPage(await api.getMessages(conversation, { before_seq: before }));
    } catch (error) {
      setOlderError(getErrorMessage(error));
    } finally {
      loadingOlder.current = false;
      setIsLoadingOlder(false);
    }
  }, [api, conversation, applyPage]);

  useEffect(() => {
    void loadInitial();
  }, [loadInitial]);

  return { isLoading, loadError, hasOlder, isLoadingOlder, olderError, loadInitial, loadOlder };
}
