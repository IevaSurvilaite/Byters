import { Pressable, StyleSheet, Text, View } from "react-native";
import type { Conversation } from "../api/types";
import { conversationTitle, formatMessageTime, messagePreview } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";
import { Avatar } from "./Avatar";

interface ConversationRowProps {
  conversation: Conversation;
  currentUserId: number | undefined;
  onPress: () => void;
}

/** A conversation with its newest message and when it was sent (FR-2.4). */
export function ConversationRow({ conversation, currentUserId, onPress }: ConversationRowProps) {
  const title = conversationTitle(conversation);
  const preview = messagePreview(conversation, currentUserId);
  const lastMessage = conversation.last_message;
  const time = lastMessage ? formatMessageTime(lastMessage.created_at) : "";

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.conversations.rowLabel(title, preview)}
      onPress={onPress}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <Avatar label={title} size={44} />

      <View style={styles.body}>
        <View style={styles.topLine}>
          <Text style={styles.title} numberOfLines={1}>
            {title}
          </Text>
          {time ? <Text style={styles.time}>{time}</Text> : null}
        </View>
        <Text style={[styles.preview, lastMessage?.is_deleted && styles.deleted]} numberOfLines={1}>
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
    backgroundColor: colors.background,
  },
  pressed: {
    backgroundColor: colors.segment,
  },
  body: {
    flex: 1,
    marginLeft: 12,
  },
  topLine: {
    flexDirection: "row",
    alignItems: "baseline",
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
    fontSize: 12,
  },
  preview: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 14,
  },
  deleted: {
    fontStyle: "italic",
  },
});
