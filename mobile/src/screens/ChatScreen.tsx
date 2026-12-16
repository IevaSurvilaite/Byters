import { useLayoutEffect, useMemo, useState } from "react";
import { Feather } from "@expo/vector-icons";
import { KeyboardAvoidingView, Platform, Pressable, StyleSheet, View } from "react-native";
import { useHeaderHeight } from "@react-navigation/elements";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { ConversationRef } from "../api";
import type { ChatMessage, PickedFile } from "../api/types";
import { useAuth } from "../auth/AuthContext";
import { useChat } from "../hooks/useChat";
import type { ChatItem } from "../hooks/chatState";
import { useActionDialog } from "../components/ActionDialog";
import { ConnectionBanner } from "../components/ConnectionBanner";
import { FormError } from "../components/FormError";
import { MessageComposer } from "../components/MessageComposer";
import { MessageList } from "../components/MessageList";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "Chat">;

export function ChatScreen({ navigation, route }: Props) {
  const { session } = useAuth();
  const headerHeight = useHeaderHeight();
  const { type, id } = route.params.conversation;
  const conversation = useMemo<ConversationRef>(() => ({ type, id }), [type, id]);
  const currentUser = useMemo(
    () => ({ id: session?.user.id ?? 0, display_name: session?.user.display_name ?? "" }),
    [session],
  );
  const chat = useChat(conversation, currentUser);
  const [editing, setEditing] = useState<ChatMessage>();
  const { dialog, show } = useActionDialog();

  // Channels get an info button that opens members, leave and remove.
  useLayoutEffect(() => {
    if (type !== "channel") return;
    navigation.setOptions({
      headerRight: () => (
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={text.chat.channelInfo}
          onPress={() => navigation.navigate("ChannelInfo", { channelId: id, name: route.params.name })}
          hitSlop={13}
        >
          <Feather name="info" size={22} color={colors.onHeader} />
        </Pressable>
      ),
    });
  }, [navigation, type, id, route.params.name]);

  const confirmDelete = (message: ChatMessage) =>
    show({
      title: text.chat.deleteConfirmTitle,
      message: text.chat.deleteConfirmMessage,
      actions: [{ label: text.chat.delete, destructive: true, onPress: () => void chat.remove(message) }],
    });

  const showActions = ({ message }: ChatItem) =>
    show({
      title: text.chat.messageActions,
      actions: [
        { label: text.chat.edit, onPress: () => setEditing(message) },
        { label: text.chat.delete, destructive: true, onPress: () => confirmDelete(message) },
      ],
    });

  const submit = async (draft: string, file?: PickedFile) => {
    if (!editing) return chat.send(draft, file);
    const saved = await chat.edit(editing, draft);
    if (saved) setEditing(undefined);
    return saved;
  };

  const renderMessages = () => {
    if (chat.isLoading && chat.items.length === 0) {
      return <StateMessage loading description={text.chat.loading} />;
    }
    if (chat.loadError && chat.items.length === 0) {
      return (
        <StateMessage
          title={text.chat.loadFailed}
          description={chat.loadError}
          actionLabel={text.common.retry}
          onAction={() => void chat.loadInitial()}
        />
      );
    }
    if (chat.items.length === 0) {
      return <StateMessage icon="message-square" title={text.chat.emptyTitle} description={text.chat.emptyDescription} />;
    }
    return (
      <MessageList
        items={chat.items}
        currentUserId={currentUser.id}
        showSenderNames={type === "channel"}
        older={{
          hasOlder: chat.hasOlder,
          isLoading: chat.isLoadingOlder,
          error: chat.olderError,
          onRetry: () => void chat.loadOlder(),
        }}
        onLoadOlder={() => void chat.loadOlder()}
        onRetryMessage={chat.retry}
        onDismissMessage={chat.dismiss}
        onMessageActions={showActions}
        onOpenAttachment={chat.openAttachment}
      />
    );
  };

  return (
    <KeyboardAvoidingView
      style={styles.container}
      behavior={Platform.OS === "ios" ? "padding" : "height"}
      keyboardVerticalOffset={headerHeight}
    >
      <ConnectionBanner />
      <View style={styles.messages}>{renderMessages()}</View>
      {chat.actionError && (
        <View style={styles.error}>
          <FormError message={chat.actionError} />
        </View>
      )}
      <MessageComposer
        onSend={submit}
        // A file sent without text has content null; editing it adds text to the file.
        editingText={editing ? (editing.content ?? "") : undefined}
        onCancelEdit={() => setEditing(undefined)}
      />
      {dialog}
    </KeyboardAvoidingView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  messages: {
    flex: 1,
  },
  error: {
    paddingHorizontal: 12,
  },
});
