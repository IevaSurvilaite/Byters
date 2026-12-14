import { useCallback, useState } from "react";
import { FlatList, Pressable, StyleSheet, Text, View } from "react-native";
import { Feather } from "@expo/vector-icons";
import { useFocusEffect } from "@react-navigation/native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { Channel, ChannelMember } from "../api/types";
import { getErrorMessage } from "../api/errors";
import { useApi, useAuth } from "../auth/AuthContext";
import { useChannelDetails } from "../hooks/useChannelDetails";
import { useActionDialog, type DialogOptions } from "../components/ActionDialog";
import { ChannelMemberRow } from "../components/ChannelMemberRow";
import { FormError } from "../components/FormError";
import { PrimaryButton } from "../components/PrimaryButton";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "ChannelInfo">;

function confirmation(title: string, message: string, actionLabel: string, onConfirm: () => void): DialogOptions {
  return { title, message, actions: [{ label: actionLabel, destructive: true, onPress: onConfirm }] };
}

interface HeaderProps {
  channel: Channel;
  isOwner: boolean;
  actionError?: string;
  isJoining: boolean;
  isLeaving: boolean;
  onJoin: () => void;
  onLeave: () => void;
  onOpenChat: () => void;
  onInvite: () => void;
}

function ChannelHeader(props: HeaderProps) {
  const { channel, isOwner, actionError, isJoining, isLeaving, onJoin, onLeave, onOpenChat, onInvite } = props;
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
        {channel.is_member && <PrimaryButton title={text.chat.openChat} onPress={onOpenChat} />}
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
        <View style={styles.sectionRow}>
          <Text style={styles.sectionTitle}>{text.channels.members}</Text>
          {isOwner && (
            // FR-3.4: only the owner adds people to the channel.
            <Pressable accessibilityRole="button" onPress={onInvite} style={styles.inviteButton}>
              <Feather name="user-plus" size={16} color={colors.primary} />
              <Text style={styles.inviteText}>{text.channels.invite}</Text>
            </Pressable>
          )}
        </View>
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
  const {
    channel,
    members,
    isLoading,
    loadError,
    actionError,
    pendingAction,
    load,
    join,
    leave,
    removeMember,
    transferOwnership,
  } = useChannelDetails(channelId);

  useFocusEffect(
    useCallback(() => {
      void load();
    }, [load]),
  );

  const api = useApi();
  const { dialog, show } = useActionDialog();
  const [chatError, setChatError] = useState<string>();

  const openChannelChat = () =>
    navigation.navigate("Chat", { conversation: { type: "channel", id: channelId }, name: route.params.name });

  // FR-2.1: writing to a member opens the existing direct chat or creates it.
  const openDirectChat = async (member: ChannelMember) => {
    setChatError(undefined);
    try {
      const conversation = await api.createDirectConversation(member.user.id);
      navigation.navigate("Chat", {
        conversation: { type: "direct", id: conversation.id },
        name: conversation.participant.display_name,
      });
    } catch (error) {
      setChatError(getErrorMessage(error));
    }
  };

  const isOwner = members.some((member) => member.user.id === currentUserId && member.role === "owner");

  const askLeave = () => {
    if (!channel) return;
    show(
      confirmation(text.channels.leaveConfirmTitle, text.channels.leaveConfirmMessage(channel.name), text.channels.leave, () =>
        // Back to the main tabs: the channel chat behind this screen is no longer allowed (BR-8).
        void leave().then((left) => left && navigation.popToTop()),
      ),
    );
  };

  // FR-3.6: the owner hands the channel over to another member and becomes a regular member.
  const askTransfer = (member: ChannelMember) =>
    show({
      title: text.channels.transferConfirmTitle,
      message: text.channels.transferConfirmMessage(member.user.display_name),
      actions: [{ label: text.channels.transfer, onPress: () => void transferOwnership(member.user.id) }],
    });

  const showMemberActions = (member: ChannelMember) =>
    show({
      title: member.user.display_name,
      actions: [
        { label: text.channels.transfer, onPress: () => askTransfer(member) },
        { label: text.channels.removeFromChannel, destructive: true, onPress: () => askRemove(member) },
      ],
    });

  const askRemove = (member: ChannelMember) =>
    show(
      confirmation(
        text.channels.removeConfirmTitle,
        text.channels.removeConfirmMessage(member.user.display_name),
        text.channels.remove,
        () => void removeMember(member.user.id),
      ),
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
            actionError={chatError ?? actionError ?? loadError}
            isJoining={pendingAction === "join"}
            isLeaving={pendingAction === "leave"}
            onJoin={() => void join()}
            onLeave={askLeave}
            onOpenChat={openChannelChat}
            onInvite={() =>
              navigation.navigate("UserSearch", {
                purpose: "invite",
                channelId,
                name: route.params.name,
                memberIds: members.map((member) => member.user.id),
              })
            }
          />
        }
        renderItem={({ item }) => {
          const isCurrentUser = item.user.id === currentUserId;
          // FR-3.4 / FR-3.6 / BR-13: only the owner manages members, and never themselves.
          const canManage = isOwner && !isCurrentUser;
          return (
            <ChannelMemberRow
              member={item}
              isCurrentUser={isCurrentUser}
              onManage={canManage ? () => showMemberActions(item) : undefined}
              isBusy={pendingAction === `remove:${item.user.id}` || pendingAction === `transfer:${item.user.id}`}
              onMessage={isCurrentUser ? undefined : () => void openDirectChat(item)}
            />
          );
        }}
        ItemSeparatorComponent={Separator}
      />
      {dialog}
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
    gap: 12,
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
  sectionRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginTop: 12,
  },
  inviteButton: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    minHeight: 48,
    paddingLeft: 12,
  },
  inviteText: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: "600",
  },
  sectionTitle: {
    marginTop: 12,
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
