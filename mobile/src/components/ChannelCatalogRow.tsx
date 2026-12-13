import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { Channel } from "../api/types";
import { text } from "../translations";
import { colors } from "../theme";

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
      <View style={styles.avatar}>
        <Text style={styles.avatarText}>{text.conversations.channelAvatar}</Text>
      </View>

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
        <Text style={styles.joined}>{text.channels.joined}</Text>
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
            <ActivityIndicator color={colors.onPrimary} />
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
    backgroundColor: colors.title,
  },
  avatarText: {
    color: colors.onPrimary,
    fontSize: 20,
    fontWeight: "700",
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
  joined: {
    color: colors.muted,
    fontSize: 14,
    fontWeight: "600",
  },
  joinButton: {
    minHeight: 40,
    minWidth: 112,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 14,
    borderRadius: 8,
    backgroundColor: colors.primary,
  },
  joinText: {
    color: colors.onPrimary,
    fontSize: 14,
    fontWeight: "600",
  },
});
