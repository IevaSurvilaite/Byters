import { useCallback, useLayoutEffect, useMemo, useRef, useState } from "react";
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from "react-native";
import { useFocusEffect } from "@react-navigation/native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { Conversation } from "../api/types";
import { useAuth } from "../auth/AuthContext";
import { useConversations } from "../hooks/useConversations";
import { ConversationRow } from "../components/ConversationRow";
import { SegmentedTabs } from "../components/SegmentedTabs";
import { StateMessage } from "../components/StateMessage";
import { FormError } from "../components/FormError";
import { conversationKey, conversationTitle } from "../utils/format";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "Conversations">;
type Tab = "direct" | "channel";

const TABS: { value: Tab; label: string }[] = [
  { value: "direct", label: "Privatūs" },
  { value: "channel", label: "Kanalai" },
];

export function ConversationsScreen({ navigation }: Props) {
  const { session, signOut } = useAuth();
  const { conversations, isLoading, isRefreshing, error, load } = useConversations();
  const [tab, setTab] = useState<Tab>("direct");
  const hasLoadedOnce = useRef(false);

  useLayoutEffect(() => {
    navigation.setOptions({
      headerRight: () => (
        <Pressable
          accessibilityRole="button"
          onPress={() => void signOut()}
          hitSlop={8}
          style={styles.headerButton}
        >
          <Text style={styles.headerButtonText}>Atsijungti</Text>
        </Pressable>
      ),
    });
  }, [navigation, signOut]);

  useFocusEffect(
    useCallback(() => {
      void load(hasLoadedOnce.current ? "silent" : "initial");
      hasLoadedOnce.current = true;
    }, [load]),
  );

  const visible = useMemo(
    () => conversations.filter((conversation) => conversation.type === tab),
    [conversations, tab],
  );

  const openConversation = (conversation: Conversation) => {
    navigation.navigate("Chat", {
      conversation:
        conversation.type === "direct"
          ? { type: "direct", id: conversation.id }
          : { type: "channel", id: conversation.channel_id },
      title: conversationTitle(conversation),
    });
  };

  const renderBody = () => {
    if (isLoading && conversations.length === 0) {
      return <StateMessage loading description="Kraunami pokalbiai..." />;
    }

    if (error && conversations.length === 0) {
      return (
        <StateMessage
          title="Nepavyko užkrauti pokalbių"
          description={error}
          actionLabel="Bandyti dar kartą"
          onAction={() => void load("initial")}
        />
      );
    }

    return (
      <FlatList
        data={visible}
        keyExtractor={conversationKey}
        renderItem={({ item }) => (
          <ConversationRow
            conversation={item}
            currentUserId={session?.user.id}
            onPress={() => openConversation(item)}
          />
        )}
        ItemSeparatorComponent={() => <View style={styles.separator} />}
        refreshControl={
          <RefreshControl
            refreshing={isRefreshing}
            onRefresh={() => void load("refresh")}
            colors={[colors.primary]}
          />
        }
        ListHeaderComponent={
          error ? (
            <View style={styles.inlineError}>
              <FormError message={error} />
            </View>
          ) : undefined
        }
        ListEmptyComponent={
          <StateMessage
            title={tab === "direct" ? "Privačių pokalbių dar nėra" : "Kanalų dar nėra"}
            description={
              tab === "direct"
                ? "Kai pradėsi pokalbį, jis atsiras čia."
                : "Kanalai, kurių narys esi, atsiras čia."
            }
          />
        }
        contentContainerStyle={visible.length === 0 ? styles.emptyList : undefined}
      />
    );
  };

  return (
    <View style={styles.container}>
      <SegmentedTabs tabs={TABS} selected={tab} onSelect={setTab} />
      {renderBody()}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  headerButton: {
    minHeight: 44,
    justifyContent: "center",
    paddingHorizontal: 4,
  },
  headerButtonText: {
    color: colors.primary,
    fontSize: 16,
    fontWeight: "600",
  },
  separator: {
    height: StyleSheet.hairlineWidth,
    marginLeft: 76,
    backgroundColor: colors.border,
  },
  inlineError: {
    paddingHorizontal: 12,
  },
  emptyList: {
    flexGrow: 1,
  },
});
