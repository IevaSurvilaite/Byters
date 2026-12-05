import { Pressable, StyleSheet, Text, View } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useAuth } from "../auth/AuthContext";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "Login">;

export function LoginScreen({ navigation }: Props) {
  const { signIn } = useAuth();

  const signInForTesting = () =>
    signIn({
      access_token: "dev-token",
      token_type: "Bearer",
      expires_at: new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString(),
      user: {
        id: 1,
        email: "test@linkspace.lt",
        display_name: "Testas",
        created_at: new Date().toISOString(),
      },
    });

  return (
    <View style={styles.container}>
      <Text style={styles.brand}>LinkSpace</Text>
      <Text style={styles.subtitle}>Prisijungimas</Text>
      <Text style={styles.note}>Prisijungimo forma bus kitame žingsnyje.</Text>

      <Pressable
        accessibilityRole="link"
        onPress={() => navigation.navigate("Register")}
        style={styles.linkButton}
      >
        <Text style={styles.linkText}>Neturi paskyros? Registruokis</Text>
      </Pressable>

      {__DEV__ && (
        <Pressable
          accessibilityRole="button"
          onPress={() => void signInForTesting()}
          style={styles.button}
        >
          <Text style={styles.buttonText}>Bandomasis prisijungimas</Text>
        </Pressable>
      )}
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
  brand: {
    color: colors.title,
    fontSize: 36,
    fontWeight: "700",
  },
  subtitle: {
    marginTop: 8,
    color: colors.muted,
    fontSize: 18,
  },
  note: {
    marginTop: 24,
    color: colors.muted,
    textAlign: "center",
  },
  linkButton: {
    minHeight: 48,
    justifyContent: "center",
    marginTop: 16,
    paddingHorizontal: 12,
  },
  linkText: {
    color: colors.primary,
    fontWeight: "600",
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
