import { useMemo } from "react";
import { ActivityIndicator, FlatList, Pressable, StyleSheet, Text } from "react-native";
import type { ChatItem } from "../hooks/chatState";
import { text } from "../translations";
import { colors } from "../theme";
import { MessageBubble } from "./MessageBubble";

interface OlderMessagesProps {
  hasOlder: boolean;
  isLoading: boolean;
  error?: string;
  onRetry: () => void;
}

function OlderMessagesStatus({ hasOlder, isLoading, error, onRetry }: OlderMessagesProps) {
  if (isLoading) {
    return <ActivityIndicator style={styles.loader} color={colors.primary} />;
  }
  if (error) {
    return (
      <Pressable accessibilityRole="button" onPress={onRetry} style={styles.errorButton}>
        <Text style={styles.errorText}>{text.chat.olderFailed}</Text>
      </Pressable>
    );
  }
  return hasOlder ? null : <Text style={styles.beginning}>{text.chat.beginning}</Text>;
}

interface MessageListProps {
  items: ChatItem[];
  currentUserId: number;
  showSenderNames: "always" | "never";
  older: OlderMessagesProps;
  onLoadOlder: () => void;
  onRetryMessage: (item: ChatItem) => void;
}

export function MessageList(props: MessageListProps) {
  const { items, currentUserId, showSenderNames, older, onLoadOlder, onRetryMessage } = props;
  const newestFirst = useMemo(() => [...items].reverse(), [items]);

  return (
    <FlatList
      inverted
      data={newestFirst}
      keyExtractor={(item) => item.key}
      renderItem={({ item }) => {
        const own = item.message.sender.id === currentUserId;
        return (
          <MessageBubble
            item={item}
            side={own ? "own" : "other"}
            senderName={!own && showSenderNames === "always" ? item.message.sender.display_name : undefined}
            onRetry={() => onRetryMessage(item)}
          />
        );
      }}
      onEndReached={onLoadOlder}
      onEndReachedThreshold={0.3}
      keyboardShouldPersistTaps="handled"
      contentContainerStyle={styles.content}
      ListFooterComponent={<OlderMessagesStatus {...older} />}
    />
  );
}

const styles = StyleSheet.create({
  content: {
    paddingVertical: 8,
  },
  loader: {
    marginVertical: 12,
  },
  errorButton: {
    minHeight: 44,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 16,
  },
  errorText: {
    color: colors.error,
    textAlign: "center",
  },
  beginning: {
    marginVertical: 12,
    color: colors.muted,
    fontSize: 13,
    textAlign: "center",
  },
});
