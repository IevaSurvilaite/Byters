import { Feather } from "@expo/vector-icons";
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { ChannelMember } from "../api/types";
import { text } from "../translations";
import { colors } from "../theme";
import { Avatar } from "./Avatar";

interface ChannelMemberRowProps {
  member: ChannelMember;
  isCurrentUser: boolean;
  /** Given only to the owner, for other members: opens transfer ownership / remove. */
  onManage?: () => void;
  /** A transfer or removal for this member is in progress. */
  isBusy: boolean;
  /** Opens a direct chat with this member; not given for the current user. */
  onMessage?: () => void;
}

export function ChannelMemberRow({ member, isCurrentUser, onManage, isBusy, onMessage }: ChannelMemberRowProps) {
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
          style={styles.iconButton}
        >
          <Feather name="message-circle" size={20} color={colors.primary} />
        </Pressable>
      )}
      {onManage &&
        (isBusy ? (
          <ActivityIndicator style={styles.iconButton} color={colors.primary} />
        ) : (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={text.channels.manageMember(name)}
            onPress={onManage}
            style={styles.iconButton}
          >
            <Feather name="more-vertical" size={20} color={colors.muted} />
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
  iconButton: {
    minWidth: 48,
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
  },
});
