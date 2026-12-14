import { StyleSheet, Text, View } from "react-native";
import { avatarTint } from "../theme";

interface AvatarProps {
  /** Text the letter is taken from; also picks the tint, so a name keeps its color. */
  label: string;
  /** Overrides the first letter, e.g. "#" for channels. */
  letter?: string;
  size?: number;
}

/** Square tinted avatar with one letter. */
export function Avatar({ label, letter, size = 40 }: AvatarProps) {
  const tint = avatarTint(label);
  const shown = letter ?? (label.replace(/^#/, "").charAt(0).toUpperCase() || "?");

  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      style={[styles.box, { width: size, height: size, backgroundColor: tint.background }]}
    >
      <Text style={[styles.letter, { color: tint.text, fontSize: Math.round(size * 0.42) }]}>{shown}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  box: {
    alignItems: "center",
    justifyContent: "center",
  },
  letter: {
    fontWeight: "600",
  },
});
