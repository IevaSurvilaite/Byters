import { useState } from "react";
import { ActivityIndicator, StyleSheet, View } from "react-native";
import { NavigationContainer } from "@react-navigation/native";
import { createNativeStackNavigator } from "@react-navigation/native-stack";
import { useAuth } from "../auth/AuthContext";
import { LoginScreen } from "../screens/LoginScreen";
import { RegisterScreen } from "../screens/RegisterScreen";
import { CheckEmailScreen } from "../screens/CheckEmailScreen";
import { VerifyEmailScreen } from "../screens/VerifyEmailScreen";
import { readVerificationTokenFromUrl } from "../auth/verificationLink";
import { ConversationsScreen } from "../screens/ConversationsScreen";
import { ChannelCatalogScreen } from "../screens/ChannelCatalogScreen";
import { CreateChannelScreen } from "../screens/CreateChannelScreen";
import { ChannelInfoScreen } from "../screens/ChannelInfoScreen";
import { text } from "../translations";
import { colors } from "../theme";

export type AuthStackParamList = {
  Login: undefined;
  Register: undefined;
  CheckEmail: { email: string; reason: "sent" | "notVerified" | "deliveryFailed" };
};

export type AppStackParamList = {
  Conversations: undefined;
  ChannelCatalog: undefined;
  CreateChannel: undefined;
  ChannelInfo: { channelId: number; name: string };
};

const AuthStack = createNativeStackNavigator<AuthStackParamList>();
const AppStack = createNativeStackNavigator<AppStackParamList>();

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
      {status === "signedIn" ? (
        <AppStack.Navigator>
          <AppStack.Screen
            name="Conversations"
            component={ConversationsScreen}
            options={{ title: text.conversations.title }}
          />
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
