import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { Channel } from "../api/types";
import { text } from "../translations";
import { colors } from "../theme";
import { Avatar } from "./Avatar";

interface ChannelCatalogRowProps {
  channel: Channel;
  isJoining: boolean;
  onOpen: () => void;
  onJoin: () => void;
}

export function ChannelCatalogRow({ channel, isJoining, onOpen, onJoin }: ChannelCatalogRowProps) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.conversations.channelTitle(channel.name)}
      onPress={onOpen}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <Avatar label={channel.name} size={44} />

      <View style={styles.body}>
        <Text style={styles.title} numberOfLines={1}>
          {text.conversations.channelTitle(channel.name)}
        </Text>
        {channel.description ? (
          <Text style={styles.description} numberOfLines={1}>
            {channel.description}
          </Text>
        ) : null}
        <Text style={styles.meta}>{text.channels.memberCount(channel.member_count)}</Text>
      </View>

      {channel.is_member ? (
        <View style={styles.badge}>
          <Text style={styles.badgeText}>{text.channels.joined}</Text>
        </View>
      ) : (
        <Pressable
          accessibilityRole="button"
          accessibilityState={{ busy: isJoining, disabled: isJoining }}
          disabled={isJoining}
          onPress={onJoin}
          hitSlop={8}
          style={styles.joinButton}
        >
          {isJoining ? (
            <ActivityIndicator color={colors.primary} />
          ) : (
            <Text style={styles.joinText}>{text.channels.join}</Text>
          )}
        </Pressable>
      )}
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
    marginHorizontal: 12,
  },
  title: {
    color: colors.text,
    fontSize: 16,
    fontWeight: "600",
  },
  description: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 14,
  },
  meta: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 13,
  },
  badge: {
    paddingHorizontal: 8,
    paddingVertical: 4,
    backgroundColor: colors.badge,
  },
  badgeText: {
    color: colors.onBadge,
    fontSize: 12,
    fontWeight: "600",
  },
  joinButton: {
    minHeight: 36,
    minWidth: 104,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 12,
    borderWidth: 1,
    borderColor: colors.primary,
  },
  joinText: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: "600",
  },
});
