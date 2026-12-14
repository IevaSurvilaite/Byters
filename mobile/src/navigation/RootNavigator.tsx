import { useState } from "react";
import { ActivityIndicator, StyleSheet, View } from "react-native";
import { NavigationContainer, type NavigatorScreenParams } from "@react-navigation/native";
import { createNativeStackNavigator } from "@react-navigation/native-stack";
import { StatusBar } from "expo-status-bar";
import { useAuth } from "../auth/AuthContext";
import { LoginScreen } from "../screens/LoginScreen";
import { RegisterScreen } from "../screens/RegisterScreen";
import { CheckEmailScreen } from "../screens/CheckEmailScreen";
import { VerifyEmailScreen } from "../screens/VerifyEmailScreen";
import { readVerificationTokenFromUrl } from "../auth/verificationLink";
import { MainTabs, type MainTabParamList } from "./MainTabs";
import { ChannelCatalogScreen } from "../screens/ChannelCatalogScreen";
import { CreateChannelScreen } from "../screens/CreateChannelScreen";
import { ChannelInfoScreen } from "../screens/ChannelInfoScreen";
import { ChatScreen } from "../screens/ChatScreen";
import { UserSearchScreen } from "../screens/UserSearchScreen";
import type { ConversationRef } from "../api";
import { text } from "../translations";
import { colors } from "../theme";

export type AuthStackParamList = {
  Login: undefined;
  Register: undefined;
  CheckEmail: { email: string; reason: "sent" | "notVerified" | "deliveryFailed" };
};

export type AppStackParamList = {
  Main: NavigatorScreenParams<MainTabParamList>;
  ChannelCatalog: undefined;
  CreateChannel: undefined;
  ChannelInfo: { channelId: number; name: string };
  /** name is the other person (direct) or the channel name (channel). */
  Chat: { conversation: ConversationRef; name: string };
  /** direct: pick a person to chat with; invite: the channel owner adds people (memberIds are shown as members). */
  UserSearch:
    | { purpose: "direct" }
    | { purpose: "invite"; channelId: number; name: string; memberIds: number[] };
};

const AuthStack = createNativeStackNavigator<AuthStackParamList>();
const AppStack = createNativeStackNavigator<AppStackParamList>();

/** Pushed screens share the violet header of the main tabs. */
const appHeaderOptions = {
  headerStyle: { backgroundColor: colors.header },
  headerTintColor: colors.onHeader,
  headerTitleStyle: { fontWeight: "600" as const },
  headerShadowVisible: false,
};

export function RootNavigator() {
  const { status } = useAuth();
  const [verificationToken, setVerificationToken] = useState(readVerificationTokenFromUrl);

  if (verificationToken) {
    return (
      <VerifyEmailScreen token={verificationToken} onDone={() => setVerificationToken(null)} />
    );
  }

  if (status === "loading") {
    return (
      <View style={styles.loading}>
        <ActivityIndicator color={colors.primary} size="large" />
      </View>
    );
  }

  return (
    <NavigationContainer>
      {/* Every screen starts with the violet band, so the status bar text is light. */}
      <StatusBar style="light" />
      {status === "signedIn" ? (
        <AppStack.Navigator screenOptions={appHeaderOptions}>
          <AppStack.Screen name="Main" component={MainTabs} options={{ headerShown: false }} />
          <AppStack.Screen
            name="ChannelCatalog"
            component={ChannelCatalogScreen}
            options={{ title: text.channels.catalogTitle }}
          />
          <AppStack.Screen
            name="CreateChannel"
            component={CreateChannelScreen}
            options={{ title: text.channels.createTitle }}
          />
          <AppStack.Screen
            name="ChannelInfo"
            component={ChannelInfoScreen}
            options={({ route }) => ({ title: text.conversations.channelTitle(route.params.name) })}
          />
          <AppStack.Screen
            name="UserSearch"
            component={UserSearchScreen}
            options={({ route }) => ({
              title:
                route.params.purpose === "invite"
                  ? text.users.inviteTitle(route.params.name)
                  : text.users.searchTitle,
            })}
          />
          <AppStack.Screen
            name="Chat"
            component={ChatScreen}
            options={({ route }) => ({
              title:
                route.params.conversation.type === "channel"
                  ? text.conversations.channelTitle(route.params.name)
                  : route.params.name,
            })}
          />
        </AppStack.Navigator>
      ) : (
        <AuthStack.Navigator screenOptions={{ headerShown: false }}>
          <AuthStack.Screen name="Login" component={LoginScreen} />
          <AuthStack.Screen name="Register" component={RegisterScreen} />
          <AuthStack.Screen name="CheckEmail" component={CheckEmailScreen} />
        </AuthStack.Navigator>
      )}
    </NavigationContainer>
  );
}

const styles = StyleSheet.create({
  loading: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    backgroundColor: colors.background,
  },
});
