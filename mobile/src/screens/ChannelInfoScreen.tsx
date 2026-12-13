import { useCallback } from "react";
import { Alert, FlatList, Pressable, StyleSheet, Text, View } from "react-native";
import { useFocusEffect } from "@react-navigation/native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { Channel, ChannelMember } from "../api/types";
import { useAuth } from "../auth/AuthContext";
import { useChannelDetails } from "../hooks/useChannelDetails";
import { ChannelMemberRow } from "../components/ChannelMemberRow";
import { FormError } from "../components/FormError";
import { PrimaryButton } from "../components/PrimaryButton";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "ChannelInfo">;

function confirm(title: string, message: string, actionLabel: string, onConfirm: () => void) {
  Alert.alert(title, message, [
    { text: text.channels.cancel, style: "cancel" },
    { text: actionLabel, style: "destructive", onPress: onConfirm },
  ]);
}

interface HeaderProps {
  channel: Channel;
  isOwner: boolean;
  actionError?: string;
  isJoining: boolean;
  isLeaving: boolean;
  onJoin: () => void;
  onLeave: () => void;
}

function ChannelHeader({ channel, isOwner, actionError, isJoining, isLeaving, onJoin, onLeave }: HeaderProps) {
  return (
    <View>
      {/* Continues the violet navigation header; the channel name is already in its title. */}
      <View style={styles.band}>
        <Text style={styles.description}>{channel.description ?? text.channels.noDescription}</Text>
        <Text style={styles.meta}>{text.channels.memberCount(channel.member_count)}</Text>
      </View>

      <View style={styles.actions}>
        <FormError message={actionError} />
        {!channel.is_member && (
          <PrimaryButton title={text.channels.join} onPress={onJoin} loading={isJoining} />
        )}
        {channel.is_member && isOwner && <Text style={styles.note}>{text.channels.ownerCannotLeave}</Text>}
        {channel.is_member && !isOwner && (
          <Pressable
            accessibilityRole="button"
            disabled={isLeaving}
            onPress={onLeave}
            style={styles.leaveButton}
          >
            <Text style={styles.leaveText}>{text.channels.leave}</Text>
          </Pressable>
        )}
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{text.channels.members}</Text>
        {!channel.is_member && <Text style={styles.note}>{text.channels.membersOnlyForMembers}</Text>}
      </View>
    </View>
  );
}

function Separator() {
  return <View style={styles.separator} />;
}

export function ChannelInfoScreen({ navigation, route }: Props) {
  const { channelId } = route.params;
  const { session } = useAuth();
  const currentUserId = session?.user.id;
  const { channel, members, isLoading, loadError, actionError, pendingAction, load, join, leave, removeMember } =
    useChannelDetails(channelId);

  useFocusEffect(
    useCallback(() => {
      void load();
    }, [load]),
  );

  const isOwner = members.some((member) => member.user.id === currentUserId && member.role === "owner");

  const askLeave = () => {
    if (!channel) return;
    confirm(text.channels.leaveConfirmTitle, text.channels.leaveConfirmMessage(channel.name), text.channels.leave, () =>
      void leave().then((left) => left && navigation.goBack()),
    );
  };

  const askRemove = (member: ChannelMember) =>
    confirm(
      text.channels.removeConfirmTitle,
      text.channels.removeConfirmMessage(member.user.display_name),
      text.channels.remove,
      () => void removeMember(member.user.id),
    );

  if (!channel) {
    return (
      <View style={styles.container}>
        <StateMessage
          loading={isLoading}
          title={isLoading ? undefined : text.channels.infoLoadFailed}
          description={isLoading ? text.channels.infoLoading : loadError}
          actionLabel={isLoading ? undefined : text.common.retry}
          onAction={() => void load()}
        />
      </View>
    );
  }

  return (
    <View style={styles.container}>
      <FlatList
        data={members}
        keyExtractor={(member) => String(member.user.id)}
        ListHeaderComponent={
          <ChannelHeader
            channel={channel}
            isOwner={isOwner}
            actionError={actionError ?? loadError}
            isJoining={pendingAction === "join"}
            isLeaving={pendingAction === "leave"}
            onJoin={() => void join()}
            onLeave={askLeave}
          />
        }
        renderItem={({ item }) => {
          const isCurrentUser = item.user.id === currentUserId;
          // FR-3.4 / BR-13: only the owner removes members, and never themselves.
          const canRemove = isOwner && !isCurrentUser;
          return (
            <ChannelMemberRow
              member={item}
              isCurrentUser={isCurrentUser}
              onRemove={canRemove ? () => askRemove(item) : undefined}
              isRemoving={pendingAction === `remove:${item.user.id}`}
            />
          );
        }}
        ItemSeparatorComponent={Separator}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  band: {
    paddingHorizontal: 16,
    paddingTop: 4,
    paddingBottom: 18,
    backgroundColor: colors.header,
  },
  description: {
    color: colors.onHeaderMuted,
    fontSize: 15,
  },
  meta: {
    marginTop: 4,
    color: colors.onHeaderSubtle,
    fontSize: 14,
  },
  actions: {
    paddingHorizontal: 16,
    paddingTop: 16,
  },
  section: {
    paddingHorizontal: 16,
  },
  note: {
    color: colors.muted,
    fontSize: 14,
  },
  leaveButton: {
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
    borderWidth: 1,
    borderColor: colors.error,
  },
  leaveText: {
    color: colors.error,
    fontSize: 16,
    fontWeight: "600",
  },
  sectionTitle: {
    marginTop: 24,
    marginBottom: 6,
    color: colors.muted,
    fontSize: 13,
    fontWeight: "600",
  },
  separator: {
    height: StyleSheet.hairlineWidth,
    marginLeft: 64,
    backgroundColor: colors.border,
  },
});
