import { Pressable, StyleSheet, Text, View } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "Register">;

export function RegisterScreen({ navigation }: Props) {
  return (
    <View style={styles.container}>
      <Text style={styles.brand}>LinkSpace</Text>
      <Text style={styles.subtitle}>Registracija</Text>
      <Text style={styles.note}>Registracijos forma bus kitame žingsnyje.</Text>

      <Pressable
        accessibilityRole="link"
        onPress={() => navigation.navigate("Login")}
        style={styles.linkButton}
      >
        <Text style={styles.linkText}>Jau turi paskyrą? Prisijunk</Text>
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
});
