import { useCallback, useMemo, useRef } from "react";
import { Pressable, StyleSheet, View } from "react-native";
import { Feather } from "@expo/vector-icons";
import { useFocusEffect, useNavigation } from "@react-navigation/native";
import type { NativeStackNavigationProp } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import { useAuth } from "../auth/AuthContext";
import { useConversations } from "../hooks/useConversations";
import { AppHeader } from "../components/AppHeader";
import { Avatar } from "../components/Avatar";
import { ChannelActions } from "../components/ChannelActions";
import { ConnectionBanner } from "../components/ConnectionBanner";
import { ConversationList, type ConversationTab } from "../components/ConversationList";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

const TITLES: Record<ConversationTab, string> = {
  direct: text.conversations.directTitle,
  channel: text.conversations.channelsTitle,
};

/** One tab of the conversation list: direct chats or the channels the user belongs to (FR-2.4). */
function ConversationsScreen({ type }: { type: ConversationTab }) {
  const navigation = useNavigation<NativeStackNavigationProp<AppStackParamList>>();
  const { session } = useAuth();
  const { conversations, isLoading, isRefreshing, error, load } = useConversations();
  const hasLoaded = useRef(false);

  useFocusEffect(
    useCallback(() => {
      void load(hasLoaded.current ? "silent" : "initial");
      hasLoaded.current = true;
    }, [load]),
  );

  const visible = useMemo(() => conversations.filter((item) => item.type === type), [conversations, type]);
  const isEmptyBecauseOfState = conversations.length === 0 && (isLoading || error);
  const userName = session?.user.display_name ?? "";

  return (
    <View style={styles.container}>
      <AppHeader
        title={TITLES[type]}
        right={
          <View style={styles.headerActions}>
            {type === "direct" && (
              // FR-2.1: search for a person and start a direct conversation with them.
              <Pressable
                accessibilityRole="button"
                accessibilityLabel={text.users.newChat}
                onPress={() => navigation.navigate("UserSearch", { purpose: "direct" })}
                hitSlop={9}
              >
                <Feather name="search" size={22} color={colors.onHeader} />
              </Pressable>
            )}
            <Pressable
              accessibilityRole="button"
              accessibilityLabel={text.profile.openProfile}
              onPress={() => navigation.navigate("Main", { screen: "Profile" })}
              hitSlop={9}
            >
              <Avatar label={userName} size={30} />
            </Pressable>
          </View>
        }
      />
      <ConnectionBanner />
      {type === "channel" && (
        <ChannelActions
          onBrowse={() => navigation.navigate("ChannelCatalog")}
          onCreate={() => navigation.navigate("CreateChannel")}
        />
      )}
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
          tab={type}
          conversations={visible}
          currentUserId={session?.user.id}
          error={error}
          isRefreshing={isRefreshing}
          onRefresh={() => void load("refresh")}
          onOpen={(conversation) =>
            navigation.navigate(
              "Chat",
              conversation.type === "direct"
                ? { conversation: { type: "direct", id: conversation.id }, name: conversation.participant.display_name }
                : { conversation: { type: "channel", id: conversation.channel_id }, name: conversation.title },
            )
          }
        />
      )}
    </View>
  );
}

export function DirectConversationsScreen() {
  return <ConversationsScreen type="direct" />;
}

export function ChannelConversationsScreen() {
  return <ConversationsScreen type="channel" />;
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  headerActions: {
    flexDirection: "row",
    alignItems: "center",
    gap: 18,
  },
});
