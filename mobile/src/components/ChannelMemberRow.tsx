import { Feather } from "@expo/vector-icons";
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { ChannelMember } from "../api/types";
import { text } from "../translations";
import { colors } from "../theme";
import { Avatar } from "./Avatar";

interface ChannelMemberRowProps {
  member: ChannelMember;
  isCurrentUser: boolean;
  /** Given only when the current user is the owner and may remove this member. */
  onRemove?: () => void;
  isRemoving: boolean;
  /** Opens a direct chat with this member; not given for the current user. */
  onMessage?: () => void;
}

export function ChannelMemberRow({ member, isCurrentUser, onRemove, isRemoving, onMessage }: ChannelMemberRowProps) {
  const name = member.user.display_name;

  return (
    <View style={styles.row}>
      <Avatar label={name} size={36} />
      <View style={styles.body}>
        <Text style={styles.name} numberOfLines={1}>
          {isCurrentUser ? `${name} ${text.channels.you}` : name}
        </Text>
        {member.role === "owner" && <Text style={styles.role}>{text.channels.owner}</Text>}
      </View>
      {onMessage && (
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={`${text.chat.writeMessage}: ${name}`}
          onPress={onMessage}
          hitSlop={8}
          style={styles.messageButton}
        >
          <Feather name="message-circle" size={20} color={colors.primary} />
        </Pressable>
      )}
      {onRemove &&
        (isRemoving ? (
          <ActivityIndicator color={colors.error} />
        ) : (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={`${text.channels.remove}: ${name}`}
            onPress={onRemove}
            hitSlop={8}
            style={styles.removeButton}
          >
            <Text style={styles.removeText}>{text.channels.remove}</Text>
          </Pressable>
        ))}
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    alignItems: "center",
    minHeight: 60,
    paddingHorizontal: 16,
    paddingVertical: 8,
    backgroundColor: colors.background,
  },
  body: {
    flex: 1,
    marginHorizontal: 12,
  },
  name: {
    color: colors.text,
    fontSize: 16,
  },
  role: {
    marginTop: 2,
    color: colors.primary,
    fontSize: 13,
    fontWeight: "600",
  },
  messageButton: {
    minWidth: 48,
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 8,
  },
  removeButton: {
    minHeight: 48,
    justifyContent: "center",
    paddingHorizontal: 8,
  },
  removeText: {
    color: colors.error,
    fontSize: 14,
    fontWeight: "600",
  },
});
