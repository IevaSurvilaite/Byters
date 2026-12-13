import { Feather } from "@expo/vector-icons";
import { createBottomTabNavigator } from "@react-navigation/bottom-tabs";
import { ChannelConversationsScreen, DirectConversationsScreen } from "../screens/ConversationsScreen";
import { ProfileScreen } from "../screens/ProfileScreen";
import { text } from "../translations";
import { colors } from "../theme";

export type MainTabParamList = {
  Direct: undefined;
  Channels: undefined;
  Profile: undefined;
};

const Tab = createBottomTabNavigator<MainTabParamList>();

const ICONS: Record<keyof MainTabParamList, keyof typeof Feather.glyphMap> = {
  Direct: "message-circle",
  Channels: "hash",
  Profile: "user",
};

/** Bottom navigation bar between the main parts of the app. */
export function MainTabs() {
  return (
    <Tab.Navigator
      screenOptions={({ route }) => ({
        headerShown: false,
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.subtle,
        tabBarStyle: { backgroundColor: colors.surface, borderTopColor: colors.border },
        tabBarLabelStyle: { fontSize: 12 },
        tabBarIcon: ({ color, size }) => <Feather name={ICONS[route.name]} color={color} size={size} />,
      })}
    >
      <Tab.Screen name="Direct" component={DirectConversationsScreen} options={{ title: text.tabs.direct }} />
      <Tab.Screen name="Channels" component={ChannelConversationsScreen} options={{ title: text.tabs.channels }} />
      <Tab.Screen name="Profile" component={ProfileScreen} options={{ title: text.tabs.profile }} />
    </Tab.Navigator>
  );
}
