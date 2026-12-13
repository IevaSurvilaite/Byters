import type { ReactNode } from "react";
import { KeyboardAvoidingView, ScrollView, StyleSheet, Text, View } from "react-native";
import { SafeAreaView, useSafeAreaInsets } from "react-native-safe-area-context";
import { text } from "../translations";
import { colors } from "../theme";

/** Sign-in screens: the violet brand band of the app on top, the form below. */
export function AuthLayout({ title, children }: { title: string; children: ReactNode }) {
  const insets = useSafeAreaInsets();

  return (
    // The band runs under the status bar, so only the bottom edge is inset here.
    <SafeAreaView style={styles.safeArea} edges={["bottom"]}>
      <KeyboardAvoidingView
        style={styles.flex}
        // Expo apps run edge-to-edge on Android, so the window no longer shrinks
        // for the keyboard by itself; padding keeps the focused field visible.
        behavior="padding"
      >
        <ScrollView contentContainerStyle={styles.scroll} keyboardShouldPersistTaps="handled">
          <View style={[styles.band, { paddingTop: insets.top + 40 }]}>
            <View style={styles.column}>
              <Text style={styles.brand}>{text.appName}</Text>
              <Text style={styles.tagline}>{text.auth.tagline}</Text>
            </View>
          </View>
          <View style={[styles.column, styles.form]}>
            <Text accessibilityRole="header" style={styles.title}>
              {title}
            </Text>
            {children}
          </View>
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
  scroll: {
    flexGrow: 1,
  },
  band: {
    paddingHorizontal: 24,
    paddingBottom: 28,
    backgroundColor: colors.header,
  },
  column: {
    width: "100%",
    maxWidth: 480,
    alignSelf: "center",
  },
  brand: {
    color: colors.onHeader,
    fontSize: 32,
    fontWeight: "700",
  },
  tagline: {
    marginTop: 6,
    color: colors.onHeaderMuted,
    fontSize: 15,
  },
  form: {
    padding: 24,
  },
  title: {
    marginBottom: 20,
    color: colors.title,
    fontSize: 20,
    fontWeight: "600",
  },
});
