import { Pressable, StyleSheet, Text, View } from "react-native";
import type { Conversation } from "../api/types";
import { conversationTitle } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";
import { Avatar } from "./Avatar";

interface ConversationRowProps {
  conversation: Conversation;
  /** Channels open their info screen; direct chats are not pressable until messages exist. */
  onPress?: () => void;
}

/**
 * The chat screen comes back once the server has messages.
 * Until then last_message is always null, so every row shows "no messages".
 */
export function ConversationRow({ conversation, onPress }: ConversationRowProps) {
  const title = conversationTitle(conversation);

  return (
    <Pressable
      accessibilityRole={onPress ? "button" : undefined}
      accessibilityLabel={text.conversations.rowLabel(title, text.preview.noMessages)}
      disabled={!onPress}
      onPress={onPress}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <Avatar label={title} size={44} />

      <View style={styles.body}>
        <Text style={styles.title} numberOfLines={1}>
          {title}
        </Text>
        <Text style={styles.preview} numberOfLines={1}>
          {text.preview.noMessages}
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
  title: {
    color: colors.text,
    fontSize: 16,
    fontWeight: "600",
  },
  preview: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 14,
  },
});
