import { Pressable, StyleSheet, Text, View } from "react-native";
import { text } from "../translations";
import { colors } from "../theme";

interface ChannelActionsProps {
  onBrowse: () => void;
  onCreate: () => void;
}

/** Shown on the Channels tab, so the catalog is reachable even when the list fails to load. */
export function ChannelActions({ onBrowse, onCreate }: ChannelActionsProps) {
  return (
    <View style={styles.container}>
      <Pressable accessibilityRole="button" onPress={onBrowse} style={[styles.button, styles.secondary]}>
        <Text style={styles.secondaryText}>{text.channels.browse}</Text>
      </Pressable>
      <Pressable accessibilityRole="button" onPress={onCreate} style={[styles.button, styles.primary]}>
        <Text style={styles.primaryText}>{text.channels.create}</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flexDirection: "row",
    gap: 12,
    marginHorizontal: 12,
    marginBottom: 12,
  },
  button: {
    flex: 1,
    minHeight: 44,
    alignItems: "center",
    justifyContent: "center",
    borderRadius: 8,
  },
  primary: {
    backgroundColor: colors.primary,
  },
  primaryText: {
    color: colors.onPrimary,
    fontSize: 15,
    fontWeight: "600",
  },
  secondary: {
    borderWidth: 1,
    borderColor: colors.primary,
    backgroundColor: colors.surface,
  },
  secondaryText: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: "600",
  },
});
