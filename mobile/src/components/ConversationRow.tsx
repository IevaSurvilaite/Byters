import { Pressable, StyleSheet, Text, View } from "react-native";
import type { Conversation } from "../api/types";
import {
  conversationTitle,
  formatListTime,
  messagePreview,
} from "../utils/format";
import { colors } from "../theme";

interface ConversationRowProps {
  conversation: Conversation;
  currentUserId?: number;
  onPress: () => void;
}

export function ConversationRow({ conversation, currentUserId, onPress }: ConversationRowProps) {
  const isChannel = conversation.type === "channel";
  const title = conversationTitle(conversation);
  const lastMessage = conversation.last_message;
  const preview = messagePreview(lastMessage, currentUserId, isChannel);
  const initial = (isChannel ? conversation.title : title).charAt(0).toUpperCase();

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${title}. ${preview}`}
      onPress={onPress}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <View style={[styles.avatar, isChannel && styles.channelAvatar]}>
        <Text style={styles.avatarText}>{isChannel ? "#" : initial}</Text>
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
        <Text
          style={[
            styles.preview,
            (!lastMessage || lastMessage.is_deleted) && styles.previewMuted,
          ]}
          numberOfLines={1}
        >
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
