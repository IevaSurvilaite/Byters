import { Pressable, StyleSheet, Text, View } from "react-native";
import { useAuth } from "../auth/AuthContext";
import { AppHeader } from "../components/AppHeader";
import { Avatar } from "../components/Avatar";
import { text } from "../translations";
import { colors } from "../theme";

/** The signed-in user's details and sign-out. Editing the profile (FR-1.7) is not in scope yet. */
export function ProfileScreen() {
  const { session, signOut } = useAuth();
  const user = session?.user;

  return (
    <View style={styles.container}>
      <AppHeader title={text.profile.title} />
      {user && (
        <View style={styles.content}>
          <View style={styles.identity}>
            <Avatar label={user.display_name} size={64} />
            <View style={styles.names}>
              <Text style={styles.name}>{user.display_name}</Text>
              <Text style={styles.label}>{text.profile.email}</Text>
              <Text style={styles.email}>{user.email}</Text>
            </View>
          </View>

          <Pressable
            accessibilityRole="button"
            onPress={() => void signOut()}
            style={({ pressed }) => [styles.signOut, pressed && styles.pressed]}
          >
            <Text style={styles.signOutText}>{text.auth.logout}</Text>
          </Pressable>
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    padding: 16,
  },
  identity: {
    flexDirection: "row",
    alignItems: "center",
    padding: 16,
    borderWidth: StyleSheet.hairlineWidth,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
  names: {
    flex: 1,
    marginLeft: 16,
  },
  name: {
    color: colors.title,
    fontSize: 18,
    fontWeight: "600",
  },
  label: {
    marginTop: 8,
    color: colors.muted,
    fontSize: 12,
  },
  email: {
    color: colors.text,
    fontSize: 15,
  },
  signOut: {
    minHeight: 48,
    marginTop: 24,
    alignItems: "center",
    justifyContent: "center",
    borderWidth: 1,
    borderColor: colors.error,
    backgroundColor: colors.surface,
  },
  pressed: {
    backgroundColor: colors.errorBackground,
  },
  signOutText: {
    color: colors.error,
    fontSize: 16,
    fontWeight: "600",
  },
});
