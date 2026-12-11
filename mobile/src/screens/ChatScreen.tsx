import { useMemo } from "react";
import {
  ActivityIndicator,
  FlatList,
  KeyboardAvoidingView,
  Platform,
  Pressable,
  StyleSheet,
  Text,
  View,
} from "react-native";
import { useHeaderHeight } from "@react-navigation/elements";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { ConversationRef } from "../api";
import { useAuth } from "../auth/AuthContext";
import { MESSAGE_MAX_LENGTH, useChat } from "../hooks/useChat";
import { MessageBubble } from "../components/MessageBubble";
import { MessageComposer } from "../components/MessageComposer";
import { StateMessage } from "../components/StateMessage";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "Chat">;

export function ChatScreen({ route }: Props) {
  const { session } = useAuth();
  const headerHeight = useHeaderHeight();
  const { type, id } = route.params.conversation;

  const conversation = useMemo<ConversationRef>(() => ({ type, id }), [type, id]);
  const currentUser = useMemo(
    () => ({
      id: session?.user.id ?? 0,
      display_name: session?.user.display_name ?? "",
    }),
    [session],
  );

  const {
    items,
    isLoading,
    loadError,
    hasOlder,
    isLoadingOlder,
    olderError,
    loadInitial,
    loadOlder,
    send,
    retry,
  } = useChat(conversation, currentUser);

  const newestFirst = useMemo(() => [...items].reverse(), [items]);
  const isChannel = conversation.type === "channel";

  const renderMessages = () => {
    if (isLoading && items.length === 0) {
      return <StateMessage loading description="Kraunamos žinutės..." />;
    }

    if (loadError && items.length === 0) {
      return (
        <StateMessage
          title="Nepavyko užkrauti žinučių"
          description={loadError}
          actionLabel="Bandyti dar kartą"
          onAction={() => void loadInitial()}
        />
      );
    }

    if (items.length === 0) {
      return (
        <StateMessage
          title="Žinučių dar nėra"
          description="Parašyk pirmą žinutę."
        />
      );
    }

    return (
      <FlatList
        inverted
        data={newestFirst}
        keyExtractor={(item) => item.key}
        renderItem={({ item }) => (
          <MessageBubble
            item={item}
            isOwn={item.message.sender.id === currentUser.id}
            showSender={isChannel}
            onRetry={() => retry(item)}
          />
        )}
        onEndReached={() => void loadOlder()}
        onEndReachedThreshold={0.3}
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={styles.listContent}
        ListFooterComponent={
          isLoadingOlder ? (
            <ActivityIndicator style={styles.olderLoader} color={colors.primary} />
          ) : olderError ? (
            <Pressable
              accessibilityRole="button"
              onPress={() => void loadOlder()}
              style={styles.olderError}
            >
              <Text style={styles.olderErrorText}>
                Nepavyko užkrauti senesnių žinučių. Bandyti dar kartą
              </Text>
            </Pressable>
          ) : !hasOlder ? (
            <Text style={styles.beginning}>Pokalbio pradžia</Text>
          ) : undefined
        }
      />
    );
  };

  return (
    <KeyboardAvoidingView
      style={styles.container}
      behavior={Platform.OS === "ios" ? "padding" : "height"}
      keyboardVerticalOffset={headerHeight}
    >
      <View style={styles.messages}>{renderMessages()}</View>
      <MessageComposer maxLength={MESSAGE_MAX_LENGTH} onSend={send} />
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
  listContent: {
    paddingVertical: 8,
  },
  olderLoader: {
    marginVertical: 12,
  },
  olderError: {
    minHeight: 44,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 16,
  },
  olderErrorText: {
    color: colors.error,
    textAlign: "center",
  },
  beginning: {
    marginVertical: 12,
    color: colors.muted,
    fontSize: 13,
    textAlign: "center",
  },
});
