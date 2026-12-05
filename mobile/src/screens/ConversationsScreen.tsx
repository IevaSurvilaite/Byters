import { Pressable, StyleSheet, Text, View } from "react-native";
import { useAuth } from "../auth/AuthContext";
import { colors } from "../theme";

export function ConversationsScreen() {
  const { session, signOut } = useAuth();

  return (
    <View style={styles.container}>
      <Text style={styles.greeting}>Sveiki, {session?.user.display_name}!</Text>
      <Text style={styles.note}>Pokalbių sąrašas bus vėlesniame žingsnyje.</Text>

      <Pressable
        accessibilityRole="button"
        onPress={() => void signOut()}
        style={styles.button}
      >
        <Text style={styles.buttonText}>Atsijungti</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 24,
    backgroundColor: colors.background,
  },
  greeting: {
    color: colors.title,
    fontSize: 22,
    fontWeight: "700",
  },
  note: {
    marginTop: 12,
    color: colors.muted,
    textAlign: "center",
  },
  button: {
    minHeight: 48,
    justifyContent: "center",
    marginTop: 24,
    paddingHorizontal: 20,
    borderRadius: 8,
    backgroundColor: colors.primary,
  },
  buttonText: {
    color: colors.onPrimary,
    fontWeight: "600",
  },
});
