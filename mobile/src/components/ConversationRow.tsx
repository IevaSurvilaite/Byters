import { Pressable, StyleSheet, Text, View } from "react-native";
import type { Conversation } from "../api/types";
import { conversationTitle, formatListTime, messagePreview } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

interface ConversationRowProps {
  conversation: Conversation;
  currentUserId?: number;
  onPress: () => void;
}

function avatarLetter(conversation: Conversation): string {
  return conversation.type === "channel"
    ? text.conversations.channelAvatar
    : conversation.participant.display_name.charAt(0).toUpperCase();
}

export function ConversationRow({ conversation, currentUserId, onPress }: ConversationRowProps) {
  const title = conversationTitle(conversation);
  const preview = messagePreview(conversation, currentUserId);
  const lastMessage = conversation.last_message;
  const isMutedPreview = !lastMessage || lastMessage.is_deleted;

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.conversations.rowLabel(title, preview)}
      onPress={onPress}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <View style={[styles.avatar, conversation.type === "channel" && styles.channelAvatar]}>
        <Text style={styles.avatarText}>{avatarLetter(conversation)}</Text>
      </View>

      <View style={styles.body}>
        <View style={styles.topLine}>
          <Text style={styles.title} numberOfLines={1}>
            {title}
          </Text>
          {lastMessage && (
            <Text style={styles.time}>{formatListTime(lastMessage.created_at)}</Text>
          )}
        </View>
        <Text style={[styles.preview, isMutedPreview && styles.previewMuted]} numberOfLines={1}>
          {preview}
        </Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    alignItems: "center",
    minHeight: 72,
    paddingHorizontal: 16,
    paddingVertical: 10,
    backgroundColor: colors.surface,
  },
  pressed: {
    backgroundColor: colors.background,
  },
  avatar: {
    width: 48,
    height: 48,
    alignItems: "center",
    justifyContent: "center",
    borderRadius: 24,
    backgroundColor: colors.primary,
  },
  channelAvatar: {
    backgroundColor: colors.title,
  },
  avatarText: {
    color: colors.onPrimary,
    fontSize: 20,
    fontWeight: "700",
  },
  body: {
    flex: 1,
    marginLeft: 12,
  },
  topLine: {
    flexDirection: "row",
    alignItems: "center",
  },
  title: {
    flex: 1,
    color: colors.text,
    fontSize: 16,
    fontWeight: "600",
  },
  time: {
    marginLeft: 8,
    color: colors.muted,
    fontSize: 13,
  },
  preview: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 14,
  },
  previewMuted: {
    fontStyle: "italic",
  },
});
