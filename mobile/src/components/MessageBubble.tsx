import { Pressable, StyleSheet, Text, View } from "react-native";
import type { ChatItem } from "../hooks/chatState";
import { formatMessageTime } from "../utils/format";
import { colors } from "../theme";

interface MessageBubbleProps {
  item: ChatItem;
  isOwn: boolean;
  showSender: boolean;
  onRetry: () => void;
}

export function MessageBubble({ item, isOwn, showSender, onRetry }: MessageBubbleProps) {
  const { message, status } = item;
  const isDeleted = message.is_deleted;

  const statusText =
    status === "sending"
      ? "Siunčiama…"
      : `${formatMessageTime(message.created_at)}${message.is_edited && !isDeleted ? " (redaguota)" : ""}`;

  return (
    <View style={[styles.row, isOwn ? styles.rowOwn : styles.rowOther]}>
      <View
        style={[
          styles.bubble,
          isOwn ? styles.bubbleOwn : styles.bubbleOther,
          status === "failed" && styles.bubbleFailed,
        ]}
      >
        {showSender && !isOwn && (
          <Text style={styles.sender}>{message.sender.display_name}</Text>
        )}

        {isDeleted ? (
          <Text style={[styles.deleted, isOwn && styles.deletedOwn]}>Žinutė ištrinta</Text>
        ) : (
          <Text style={[styles.content, isOwn && styles.contentOwn]} selectable>
            {message.content}
          </Text>
        )}

        {message.attachment && !isDeleted && (
          <Text style={[styles.meta, isOwn && styles.metaOwn]}>
            Failas: {message.attachment.file_name}
          </Text>
        )}

        {status !== "failed" && (
          <Text style={[styles.meta, isOwn && styles.metaOwn]}>{statusText}</Text>
        )}
      </View>

      {status === "failed" && (
        <Pressable
          accessibilityRole="button"
          accessibilityLabel="Nepavyko išsiųsti. Bandyti dar kartą"
          onPress={onRetry}
          style={styles.retry}
        >
          <Text style={styles.retryText}>Nepavyko išsiųsti. Bandyti dar kartą</Text>
        </Pressable>
      )}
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
