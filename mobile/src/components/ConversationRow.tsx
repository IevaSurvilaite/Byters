import { StyleSheet, Text, View } from "react-native";
import type { Conversation } from "../api/types";
import { conversationTitle } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

interface ConversationRowProps {
  conversation: Conversation;
}

function avatarLetter(conversation: Conversation): string {
  return conversation.type === "channel"
    ? text.conversations.channelAvatar
    : conversation.participant.display_name.charAt(0).toUpperCase();
}

/**
 * Not pressable yet: the chat screen comes back once the server has messages.
 * Until then last_message is always null, so every row shows "no messages".
 */
export function ConversationRow({ conversation }: ConversationRowProps) {
  const title = conversationTitle(conversation);

  return (
    <View
      accessible
      accessibilityLabel={text.conversations.rowLabel(title, text.preview.noMessages)}
      style={styles.row}
    >
      <View style={[styles.avatar, conversation.type === "channel" && styles.channelAvatar]}>
        <Text style={styles.avatarText}>{avatarLetter(conversation)}</Text>
      </View>

      <View style={styles.body}>
        <Text style={styles.title} numberOfLines={1}>
          {title}
        </Text>
        <Text style={styles.preview} numberOfLines={1}>
          {text.preview.noMessages}
        </Text>
      </View>
    </View>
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
  title: {
    color: colors.text,
    fontSize: 16,
    fontWeight: "600",
  },
  preview: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 14,
    fontStyle: "italic",
  },
});
