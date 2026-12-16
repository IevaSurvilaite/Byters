import { useState } from "react";
import { ActivityIndicator, FlatList, Pressable, StyleSheet, Text, TextInput, View } from "react-native";
import { Feather } from "@expo/vector-icons";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import type { PublicUser } from "../api/types";
import { getErrorMessage } from "../api/errors";
import { useApi, useAuth } from "../auth/AuthContext";
import { useUserSearch } from "../hooks/useUserSearch";
import { Avatar } from "../components/Avatar";
import { FormError } from "../components/FormError";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "UserSearch">;

/**
 * One search screen for two jobs: start a direct chat (FR-2.1)
 * or, for a channel owner, add people to the channel (FR-3.4).
 */
export function UserSearchScreen({ navigation, route }: Props) {
  const params = route.params;
  const api = useApi();
  const { session } = useAuth();
  const search = useUserSearch(session?.user.id);
  const [busyUserId, setBusyUserId] = useState<number>();
  const [actionError, setActionError] = useState<string>();
  const [isFocused, setIsFocused] = useState(false);
  const [added, setAdded] = useState<number[]>(params.purpose === "invite" ? params.memberIds : []);

  const startChat = async (user: PublicUser) => {
    const conversation = await api.createDirectConversation(user.id);
    navigation.replace("Chat", {
      conversation: { type: "direct", id: conversation.id },
      name: conversation.participant.display_name,
    });
  };

  const invite = async (user: PublicUser, channelId: number) => {
    await api.addChannelMember(channelId, user.id);
    setAdded((current) => [...current, user.id]);
  };

  const choose = async (user: PublicUser) => {
    setBusyUserId(user.id);
    setActionError(undefined);
    try {
      if (params.purpose === "invite") await invite(user, params.channelId);
      else await startChat(user);
    } catch (error) {
      setActionError(getErrorMessage(error));
    } finally {
      setBusyUserId(undefined);
    }
  };

  const renderTrailing = (user: PublicUser) => {
    if (busyUserId === user.id) return <ActivityIndicator color={colors.primary} />;
    if (params.purpose === "direct") return <Feather name="message-circle" size={20} color={colors.primary} />;
    return added.includes(user.id) ? (
      <Text style={styles.addedText}>{text.users.alreadyMember}</Text>
    ) : (
      <Text style={styles.actionText}>{text.users.add}</Text>
    );
  };

  const renderEmpty = () => {
    if (!search.query.trim()) {
      return <StateMessage icon="search" title={text.users.startTitle} description={text.users.startDescription} />;
    }
    if (search.isSearching) return <StateMessage loading />;
    if (search.error) return undefined;
    return <StateMessage icon="user-x" title={text.users.noResults} />;
  };

  return (
    <View style={styles.container}>
      <View style={[styles.searchBox, isFocused && styles.searchBoxFocused]}>
        <Feather name="search" size={18} color={colors.muted} />
        <TextInput
          value={search.query}
          onChangeText={search.setQuery}
          placeholder={text.users.placeholder}
          placeholderTextColor={colors.muted}
          accessibilityLabel={text.users.placeholder}
          autoCapitalize="none"
          autoCorrect={false}
          autoFocus
          onFocus={() => setIsFocused(true)}
          onBlur={() => setIsFocused(false)}
          maxLength={254}
          style={styles.input}
        />
        {search.isSearching && search.results.length > 0 && <ActivityIndicator color={colors.primary} />}
      </View>

      <View style={styles.errors}>
        <FormError message={actionError ?? search.error} />
      </View>

      <FlatList
        data={search.query.trim() ? search.results : []}
        keyExtractor={(user) => String(user.id)}
        keyboardShouldPersistTaps="handled"
        renderItem={({ item }) => {
          const alreadyAdded = params.purpose === "invite" && added.includes(item.id);
          return (
            <Pressable
              accessibilityRole="button"
              accessibilityLabel={
                params.purpose === "invite" ? text.users.addLabel(item.display_name) : text.users.chatLabel(item.display_name)
              }
              disabled={busyUserId !== undefined || alreadyAdded}
              onPress={() => void choose(item)}
              style={({ pressed }) => [styles.row, pressed && styles.pressed]}
            >
              <Avatar label={item.display_name} size={40} />
              <Text style={styles.name} numberOfLines={1}>
                {item.display_name}
              </Text>
              <View style={styles.trailing}>{renderTrailing(item)}</View>
            </Pressable>
          );
        }}
        ItemSeparatorComponent={() => <View style={styles.separator} />}
        ListEmptyComponent={renderEmpty()}
        contentContainerStyle={search.results.length === 0 ? styles.emptyList : undefined}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  searchBox: {
    flexDirection: "row",
    alignItems: "center",
    gap: 8,
    minHeight: 48,
    margin: 16,
    marginBottom: 0,
    paddingHorizontal: 12,
    borderWidth: 1,
    borderColor: colors.inputBorder,
    backgroundColor: colors.surface,
  },
  // The whole box shows focus, so the browser outline around just the text field is hidden.
  searchBoxFocused: {
    borderColor: colors.primary,
  },
  input: {
    flex: 1,
    minHeight: 48,
    // The browser's focus ring has style "auto", which ignores a 0 width. With "solid"
    // the 0 width applies, so the ring no longer overlaps the box border.
    outlineStyle: "solid",
    outlineWidth: 0,
    color: colors.text,
    fontSize: 16,
  },
  errors: {
    paddingHorizontal: 16,
    paddingTop: 8,
  },
  row: {
    flexDirection: "row",
    alignItems: "center",
    minHeight: 60,
    paddingHorizontal: 16,
    paddingVertical: 8,
    backgroundColor: colors.background,
  },
  pressed: {
    backgroundColor: colors.segment,
  },
  name: {
    flex: 1,
    marginHorizontal: 12,
    color: colors.text,
    fontSize: 16,
  },
  trailing: {
    minWidth: 48,
    minHeight: 48,
    alignItems: "flex-end",
    justifyContent: "center",
  },
  actionText: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: "600",
  },
  addedText: {
    color: colors.muted,
    fontSize: 14,
  },
  separator: {
    height: StyleSheet.hairlineWidth,
    marginLeft: 68,
    backgroundColor: colors.border,
  },
  emptyList: {
    flexGrow: 1,
  },
});
