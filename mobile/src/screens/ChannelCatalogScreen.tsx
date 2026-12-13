import { useCallback, useLayoutEffect, useRef } from "react";
import { ActivityIndicator, FlatList, RefreshControl, StyleSheet, View } from "react-native";
import { useFocusEffect } from "@react-navigation/native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import { useChannelCatalog } from "../hooks/useChannelCatalog";
import { ChannelCatalogRow } from "../components/ChannelCatalogRow";
import { FormError } from "../components/FormError";
import { HeaderTextButton } from "../components/HeaderTextButton";
import { StateMessage } from "../components/StateMessage";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "ChannelCatalog">;

function Separator() {
  return <View style={styles.separator} />;
}

export function ChannelCatalogScreen({ navigation }: Props) {
  const { channels, isLoading, isRefreshing, isLoadingMore, joiningId, error, load, loadMore, join } =
    useChannelCatalog();
  const hasLoaded = useRef(false);

  useLayoutEffect(() => {
    navigation.setOptions({
      headerRight: () => (
        <HeaderTextButton label={text.channels.create} onPress={() => navigation.navigate("CreateChannel")} />
      ),
    });
  }, [navigation]);

  // Reload when coming back, e.g. after joining or leaving on the channel screen.
  useFocusEffect(
    useCallback(() => {
      void load(hasLoaded.current ? "silent" : "initial");
      hasLoaded.current = true;
    }, [load]),
  );

  if (channels.length === 0 && (isLoading || error)) {
    return (
      <View style={styles.container}>
        <StateMessage
          loading={isLoading}
          title={isLoading ? undefined : text.channels.catalogLoadFailed}
          description={isLoading ? text.channels.catalogLoading : error}
          actionLabel={isLoading ? undefined : text.common.retry}
          onAction={() => void load("initial")}
        />
      </View>
    );
  }

  return (
    <View style={styles.container}>
      <FlatList
        data={channels}
        keyExtractor={(channel) => String(channel.id)}
        renderItem={({ item }) => (
          <ChannelCatalogRow
            channel={item}
            isJoining={joiningId === item.id}
            onOpen={() => navigation.navigate("ChannelInfo", { channelId: item.id, name: item.name })}
            onJoin={() => void join(item.id)}
          />
        )}
        ItemSeparatorComponent={Separator}
        refreshControl={
          <RefreshControl refreshing={isRefreshing} onRefresh={() => void load("refresh")} colors={[colors.primary]} />
        }
        onEndReached={() => void loadMore()}
        onEndReachedThreshold={0.5}
        ListHeaderComponent={error ? <View style={styles.inlineError}><FormError message={error} /></View> : undefined}
        ListFooterComponent={isLoadingMore ? <ActivityIndicator style={styles.footer} color={colors.primary} /> : undefined}
        ListEmptyComponent={
          <StateMessage
            icon="hash"
            title={text.channels.catalogEmptyTitle}
            description={text.channels.catalogEmptyDescription}
            actionLabel={text.channels.create}
            onAction={() => navigation.navigate("CreateChannel")}
          />
        }
        contentContainerStyle={channels.length === 0 ? styles.emptyList : undefined}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  separator: {
    height: StyleSheet.hairlineWidth,
    marginLeft: 72,
    backgroundColor: colors.border,
  },
  inlineError: {
    paddingHorizontal: 12,
    paddingTop: 12,
  },
  footer: {
    paddingVertical: 16,
  },
  emptyList: {
    flexGrow: 1,
  },
});
