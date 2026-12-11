import { useMemo } from "react";
import { KeyboardAvoidingView, Platform, StyleSheet, View } from "react-native";
import { useHeaderHeight } from "@react-navigation/elements";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { ConversationRef } from "../api";
import { useAuth } from "../auth/AuthContext";
import { useChat } from "../hooks/useChat";
import { ConnectionBanner } from "../components/ConnectionBanner";
import { MessageComposer } from "../components/MessageComposer";
import { MessageList } from "../components/MessageList";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "Chat">;

export function ChatScreen({ route }: Props) {
  const { session } = useAuth();
  const headerHeight = useHeaderHeight();
  const { type, id } = route.params.conversation;
  const conversation = useMemo<ConversationRef>(() => ({ type, id }), [type, id]);
  const currentUser = useMemo(
    () => ({ id: session?.user.id ?? 0, display_name: session?.user.display_name ?? "" }),
    [session],
  );
  const chat = useChat(conversation, currentUser);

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
      return <StateMessage title={text.chat.emptyTitle} description={text.chat.emptyDescription} />;
    }
    return (
      <MessageList
        items={chat.items}
        currentUserId={currentUser.id}
        showSenderNames={type === "channel" ? "always" : "never"}
        older={{
          hasOlder: chat.hasOlder,
          isLoading: chat.isLoadingOlder,
          error: chat.olderError,
          onRetry: () => void chat.loadOlder(),
        }}
        onLoadOlder={() => void chat.loadOlder()}
        onRetryMessage={chat.retry}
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
      <MessageComposer onSend={chat.send} />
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
});
