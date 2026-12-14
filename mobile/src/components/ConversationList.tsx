import { FlatList, RefreshControl, StyleSheet, View } from "react-native";
import type { Conversation } from "../api/types";
import { conversationKey } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";
import { ConversationRow } from "./ConversationRow";
import { FormError } from "./FormError";
import { StateMessage } from "./StateMessage";

export type ConversationTab = Conversation["type"];

interface ConversationListProps {
  tab: ConversationTab;
  conversations: Conversation[];
  error?: string;
  isRefreshing: boolean;
  onRefresh: () => void;
  currentUserId: number | undefined;
  onOpen: (conversation: Conversation) => void;
}

const EMPTY_STATE: Record<
  ConversationTab,
  { icon: "message-circle" | "hash"; title: string; description: string }
> = {
  direct: {
    icon: "message-circle",
    title: text.conversations.emptyDirectTitle,
    description: text.conversations.emptyDirectDescription,
  },
  channel: {
    icon: "hash",
    title: text.conversations.emptyChannelsTitle,
    description: text.conversations.emptyChannelsDescription,
  },
};

function Separator() {
  return <View style={styles.separator} />;
}

export function ConversationList(props: ConversationListProps) {
  const { tab, conversations, currentUserId, error, isRefreshing, onRefresh, onOpen } = props;

  return (
    <FlatList
      data={conversations}
      keyExtractor={conversationKey}
      renderItem={({ item }) => (
        <ConversationRow
          conversation={item}
          currentUserId={currentUserId}
          onPress={() => onOpen(item)}
        />
      )}
      ItemSeparatorComponent={Separator}
      refreshControl={
        <RefreshControl refreshing={isRefreshing} onRefresh={onRefresh} colors={[colors.primary]} />
      }
      ListHeaderComponent={error ? <View style={styles.inlineError}><FormError message={error} /></View> : undefined}
      ListEmptyComponent={<StateMessage {...EMPTY_STATE[tab]} />}
      contentContainerStyle={conversations.length === 0 ? styles.emptyList : undefined}
    />
  );
}

const styles = StyleSheet.create({
  separator: {
    height: StyleSheet.hairlineWidth,
    marginLeft: 72,
    backgroundColor: colors.border,
  },
  inlineError: {
    paddingHorizontal: 12,
  },
  emptyList: {
    flexGrow: 1,
  },
});
