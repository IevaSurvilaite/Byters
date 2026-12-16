import { Platform, Pressable, StyleSheet, Text, View } from "react-native";
import type { FileAttachment } from "../api/types";
import type { ChatItem } from "../hooks/chatState";
import { formatMessageTime } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";
import { AttachmentChip } from "./AttachmentChip";

interface MessageBubbleProps {
  item: ChatItem;
  own: boolean;
  /** Shown above other people's messages in channels. */
  senderName?: string;
  /** Opens edit / delete; given only for the user's own sent, not deleted messages (FR-4.3). */
  onOpenActions?: () => void;
  onRetry: () => void;
  /** Removes a failed message that cannot be sent again (e.g. a refused file). */
  onDismiss: () => void;
  onOpenAttachment: (attachment: FileAttachment) => Promise<void>;
}

/** NFR-5.2: own messages show sending / sent; failed ones get a retry button instead. */
function statusLine({ message, status }: ChatItem, own: boolean): string {
  if (status === "sending") {
    return text.chat.sending;
  }
  const time = formatMessageTime(message.created_at);
  const edited = message.is_edited && !message.is_deleted ? ` ${text.chat.edited}` : "";
  return own ? `${time}${edited} · ${text.chat.sent}` : `${time}${edited}`;
}

export function MessageBubble(props: MessageBubbleProps) {
  const { item, own, senderName, onOpenActions, onRetry, onDismiss, onOpenAttachment } = props;
  const { message, status, failure } = item;
  // A file sent without text has content null, which does not mean it was deleted.
  const hasText = !message.is_deleted && !!message.content;
  const attachment = message.is_deleted ? null : message.attachment;

  return (
    <View style={[styles.row, own ? styles.rowOwn : styles.rowOther]}>
      <Pressable
        // Phone: long press. Computer: a click, since a mouse has no long press habit.
        onLongPress={onOpenActions}
        onPress={Platform.OS === "web" ? onOpenActions : undefined}
        disabled={!onOpenActions}
        accessibilityHint={onOpenActions ? text.chat.messageActions : undefined}
        style={({ pressed }) => [
          styles.bubble,
          own ? styles.bubbleOwn : styles.bubbleOther,
          status === "failed" && styles.bubbleFailed,
          pressed && styles.bubblePressed,
        ]}
      >
        {senderName && <Text style={styles.sender}>{senderName}</Text>}
        {message.is_deleted && <Text style={[styles.deleted, own && styles.deletedOwn]}>{text.chat.deleted}</Text>}
        {attachment && (
          <AttachmentChip
            attachment={attachment}
            own={own}
            // Only a delivered file has a download link.
            onOpen={status === "sent" && attachment.id > 0 ? onOpenAttachment : undefined}
          />
        )}
        {hasText && <Text style={[styles.content, own && styles.contentOwn]}>{message.content}</Text>}
        {status !== "failed" && <Text style={[styles.meta, own && styles.metaOwn]}>{statusLine(item, own)}</Text>}
      </Pressable>
      {status === "failed" && failure?.retryable === false && (
        <View style={styles.failure}>
          <Text style={styles.retryText}>{failure.message}</Text>
          <Pressable accessibilityRole="button" onPress={onDismiss} style={styles.dismiss} hitSlop={8}>
            <Text style={styles.dismissText}>{text.chat.dismissFailed}</Text>
          </Pressable>
        </View>
      )}
      {status === "failed" && failure?.retryable !== false && (
        <Pressable accessibilityRole="button" onPress={onRetry} style={styles.retry}>
          <Text style={styles.retryText}>{text.chat.sendFailed}</Text>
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
  },
  bubbleOwn: {
    backgroundColor: colors.primary,
  },
  bubbleOther: {
    borderWidth: StyleSheet.hairlineWidth,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
  bubbleFailed: {
    opacity: 0.7,
  },
  bubblePressed: {
    opacity: 0.8,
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
    color: colors.onHeaderMuted,
  },
  meta: {
    marginTop: 4,
    alignSelf: "flex-end",
    color: colors.muted,
    fontSize: 11,
  },
  metaOwn: {
    color: colors.onHeaderMuted,
  },
  retry: {
    minHeight: 48,
    justifyContent: "center",
  },
  failure: {
    maxWidth: "80%",
    paddingVertical: 6,
    alignItems: "flex-end",
  },
  dismiss: {
    minHeight: 40,
    justifyContent: "center",
  },
  dismissText: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: "600",
  },
  retryText: {
    color: colors.error,
    fontSize: 13,
    fontWeight: "600",
  },
});
