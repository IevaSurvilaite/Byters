import { useMemo } from "react";
import { ActivityIndicator, FlatList, Pressable, StyleSheet, Text } from "react-native";
import type { FileAttachment } from "../api/types";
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
  showSenderNames: boolean;
  older: OlderMessagesProps;
  onLoadOlder: () => void;
  onRetryMessage: (item: ChatItem) => void;
  onDismissMessage: (item: ChatItem) => void;
  onMessageActions: (item: ChatItem) => void;
  onOpenAttachment: (attachment: FileAttachment) => Promise<void>;
}

/** Newest message at the bottom; scrolling up loads older pages (FR-4.2). */
export function MessageList(props: MessageListProps) {
  const { items, currentUserId, showSenderNames, older, onLoadOlder, onRetryMessage, onMessageActions } = props;
  const { onDismissMessage, onOpenAttachment } = props;
  const newestFirst = useMemo(() => [...items].reverse(), [items]);

  return (
    <FlatList
      inverted
      data={newestFirst}
      keyExtractor={(item) => item.key}
      renderItem={({ item }) => {
        const own = item.message.sender.id === currentUserId;
        const canChange = own && item.status === "sent" && !item.message.is_deleted;
        return (
          <MessageBubble
            item={item}
            own={own}
            senderName={!own && showSenderNames ? item.message.sender.display_name : undefined}
            onOpenActions={canChange ? () => onMessageActions(item) : undefined}
            onRetry={() => onRetryMessage(item)}
            onDismiss={() => onDismissMessage(item)}
            onOpenAttachment={onOpenAttachment}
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
    minHeight: 48,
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
