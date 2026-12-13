import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { ChannelMember } from "../api/types";
import { text } from "../translations";
import { colors } from "../theme";

interface ChannelMemberRowProps {
  member: ChannelMember;
  isCurrentUser: boolean;
  /** Given only when the current user is the owner and may remove this member. */
  onRemove?: () => void;
  isRemoving: boolean;
}

export function ChannelMemberRow({ member, isCurrentUser, onRemove, isRemoving }: ChannelMemberRowProps) {
  const name = member.user.display_name;

  return (
    <View style={styles.row}>
      <View style={styles.avatar}>
        <Text style={styles.avatarText}>{name.charAt(0).toUpperCase()}</Text>
      </View>
      <View style={styles.body}>
        <Text style={styles.name} numberOfLines={1}>
          {isCurrentUser ? `${name} ${text.channels.you}` : name}
        </Text>
        {member.role === "owner" && <Text style={styles.role}>{text.channels.owner}</Text>}
      </View>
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
    backgroundColor: colors.surface,
  },
  avatar: {
    width: 40,
    height: 40,
    alignItems: "center",
    justifyContent: "center",
    borderRadius: 20,
    backgroundColor: colors.primary,
  },
  avatarText: {
    color: colors.onPrimary,
    fontSize: 17,
    fontWeight: "700",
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
  removeButton: {
    minHeight: 40,
    justifyContent: "center",
    paddingHorizontal: 8,
  },
  removeText: {
    color: colors.error,
    fontSize: 14,
    fontWeight: "600",
  },
});
