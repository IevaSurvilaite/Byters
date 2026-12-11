import { Pressable, StyleSheet, Text, View } from "react-native";
import type { ChatItem } from "../hooks/chatState";
import { formatMessageTime } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

export type BubbleSide = "own" | "other";

interface MessageBubbleProps {
  item: ChatItem;
  side: BubbleSide;
  senderName?: string;
  onRetry: () => void;
}

function statusLine({ message, status }: ChatItem): string {
  if (status === "sending") {
    return text.chat.sending;
  }
  const time = formatMessageTime(message.created_at);
  return message.is_edited && !message.is_deleted ? `${time} ${text.chat.edited}` : time;
}

function RetryButton({ onPress }: { onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.chat.sendFailed}
      onPress={onPress}
      style={styles.retry}
    >
      <Text style={styles.retryText}>{text.chat.sendFailed}</Text>
    </Pressable>
  );
}

export function MessageBubble({ item, side, senderName, onRetry }: MessageBubbleProps) {
  const { message, status } = item;
  const own = side === "own";
  const metaStyle = [styles.meta, own && styles.metaOwn];

  return (
    <View style={[styles.row, own ? styles.rowOwn : styles.rowOther]}>
      <View
        style={[
          styles.bubble,
          own ? styles.bubbleOwn : styles.bubbleOther,
          status === "failed" && styles.bubbleFailed,
        ]}
      >
        {senderName && <Text style={styles.sender}>{senderName}</Text>}
        {message.is_deleted ? (
          <Text style={[styles.deleted, own && styles.deletedOwn]}>{text.chat.deleted}</Text>
        ) : (
          <Text style={[styles.content, own && styles.contentOwn]} selectable>
            {message.content}
          </Text>
        )}
        {message.attachment && !message.is_deleted && (
          <Text style={metaStyle}>{text.chat.attachment(message.attachment.file_name)}</Text>
        )}
        {status !== "failed" && <Text style={metaStyle}>{statusLine(item)}</Text>}
      </View>
      {status === "failed" && <RetryButton onPress={onRetry} />}
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    marginVertical: 3,
    paddingHorizontal: 12,
  },
  rowOwn: {
    alignItems: "flex-end",
  },
  rowOther: {
    alignItems: "flex-start",
  },
  bubble: {
    maxWidth: "80%",
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 16,
  },
  bubbleOwn: {
    borderBottomRightRadius: 4,
    backgroundColor: colors.primary,
  },
  bubbleOther: {
    borderBottomLeftRadius: 4,
    backgroundColor: colors.surface,
  },
  bubbleFailed: {
    opacity: 0.7,
  },
  sender: {
    marginBottom: 2,
    color: colors.primary,
    fontSize: 13,
    fontWeight: "700",
  },
  content: {
    color: colors.text,
    fontSize: 16,
  },
  contentOwn: {
    color: colors.onPrimary,
  },
  deleted: {
    color: colors.muted,
    fontSize: 15,
    fontStyle: "italic",
  },
  deletedOwn: {
    color: "#DCE3FA",
  },
  meta: {
    marginTop: 4,
    alignSelf: "flex-end",
    color: colors.muted,
    fontSize: 11,
  },
  metaOwn: {
    color: "#DCE3FA",
  },
  retry: {
    minHeight: 44,
    justifyContent: "center",
  },
  retryText: {
    color: colors.error,
    fontSize: 13,
    fontWeight: "600",
  },
});
