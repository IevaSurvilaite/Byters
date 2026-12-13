import { StyleSheet, Text, View } from "react-native";
import { useConnectionState } from "../realtime/useConnectionState";
import { text } from "../translations";
import { colors } from "../theme";

export function ConnectionBanner() {
  const state = useConnectionState();
  if (state !== "reconnecting") {
    return null;
  }

  return (
    <View accessibilityRole="alert" style={styles.banner}>
      <Text style={styles.text}>{text.realtime.offline}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  banner: {
    paddingHorizontal: 16,
    paddingVertical: 8,
    backgroundColor: colors.warning,
  },
  text: {
    color: colors.onWarning,
    fontSize: 14,
    fontWeight: "600",
    textAlign: "center",
  },
});
