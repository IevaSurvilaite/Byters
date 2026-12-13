import { Pressable, StyleSheet, Text } from "react-native";
import { colors } from "../theme";

interface HeaderTextButtonProps {
  label: string;
  onPress: () => void;
}

export function HeaderTextButton({ label, onPress }: HeaderTextButtonProps) {
  return (
    <Pressable accessibilityRole="button" onPress={onPress} hitSlop={8} style={styles.button}>
      <Text style={styles.label}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    minHeight: 44,
    justifyContent: "center",
    paddingHorizontal: 4,
  },
  label: {
    color: colors.primary,
    fontSize: 16,
    fontWeight: "600",
  },
});
