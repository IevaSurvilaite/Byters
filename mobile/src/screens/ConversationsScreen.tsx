import { useCallback, useLayoutEffect, useMemo, useRef, useState } from "react";
import { StyleSheet, View } from "react-native";
import { useFocusEffect } from "@react-navigation/native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { Conversation } from "../api/types";
import { useAuth } from "../auth/AuthContext";
import { useConversations } from "../hooks/useConversations";
import { ConnectionBanner } from "../components/ConnectionBanner";
import { ConversationList, type ConversationTab } from "../components/ConversationList";
import { HeaderTextButton } from "../components/HeaderTextButton";
import { SegmentedTabs } from "../components/SegmentedTabs";
import { StateMessage } from "../components/StateMessage";
import { conversationTitle } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "Conversations">;

const TABS: { value: ConversationTab; label: string }[] = [
  { value: "direct", label: text.conversations.tabDirect },
  { value: "channel", label: text.conversations.tabChannels },
];

function chatParams(conversation: Conversation): AppStackParamList["Chat"] {
  const ref =
    conversation.type === "direct"
      ? { type: "direct" as const, id: conversation.id }
      : { type: "channel" as const, id: conversation.channel_id };
  return { conversation: ref, title: conversationTitle(conversation) };
}

export function ConversationsScreen({ navigation }: Props) {
  const { session, signOut } = useAuth();
  const { conversations, isLoading, isRefreshing, error, load } = useConversations();
  const [tab, setTab] = useState<ConversationTab>("direct");
  const hasLoaded = useRef(false);

  useLayoutEffect(() => {
    navigation.setOptions({
      headerRight: () => <HeaderTextButton label={text.auth.logout} onPress={() => void signOut()} />,
    });
  }, [navigation, signOut]);

  useFocusEffect(
    useCallback(() => {
      void load(hasLoaded.current ? "silent" : "initial");
      hasLoaded.current = true;
    }, [load]),
  );

  const visible = useMemo(() => conversations.filter((item) => item.type === tab), [conversations, tab]);
  const isEmptyBecauseOfState = conversations.length === 0 && (isLoading || error);

  return (
    <View style={styles.container}>
      <ConnectionBanner />
      <SegmentedTabs tabs={TABS} selected={tab} onSelect={setTab} />
      {isEmptyBecauseOfState ? (
        <StateMessage
          loading={isLoading}
          title={isLoading ? undefined : text.conversations.loadFailed}
          description={isLoading ? text.conversations.loading : error}
          actionLabel={isLoading ? undefined : text.common.retry}
          onAction={() => void load("initial")}
        />
      ) : (
        <ConversationList
          tab={tab}
          conversations={visible}
          currentUserId={session?.user.id}
          error={error}
          isRefreshing={isRefreshing}
          onRefresh={() => void load("refresh")}
          onOpen={(conversation) => navigation.navigate("Chat", chatParams(conversation))}
        />
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
});
