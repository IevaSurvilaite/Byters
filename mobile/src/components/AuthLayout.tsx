import type { ReactNode } from "react";
import {
  KeyboardAvoidingView,
  ScrollView,
  StyleSheet,
  Text,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { text } from "../translations";
import { colors } from "../theme";

export function AuthLayout({ title, children }: { title: string; children: ReactNode }) {
  return (
    <SafeAreaView style={styles.safeArea}>
      <KeyboardAvoidingView
        style={styles.flex}
        // Expo apps run edge-to-edge on Android, so the window no longer shrinks
        // for the keyboard by itself; padding keeps the focused field visible.
        behavior="padding"
      >
        <ScrollView
          contentContainerStyle={styles.content}
          keyboardShouldPersistTaps="handled"
        >
          <Text style={styles.brand}>{text.appName}</Text>
          <Text style={styles.title}>{title}</Text>
          {children}
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: colors.background,
  },
  flex: {
    flex: 1,
  },
  content: {
    flexGrow: 1,
    justifyContent: "center",
    width: "100%",
    maxWidth: 480,
    alignSelf: "center",
    padding: 24,
  },
  brand: {
    color: colors.title,
    fontSize: 36,
    fontWeight: "700",
    textAlign: "center",
  },
  title: {
    marginTop: 8,
    marginBottom: 32,
    color: colors.muted,
    fontSize: 18,
    textAlign: "center",
  },
});
