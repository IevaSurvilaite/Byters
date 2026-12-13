import { Pressable, StyleSheet, Text } from "react-native";
import { colors } from "../theme";

interface LinkButtonProps {
  label: string;
  onPress: () => void;
  disabled?: boolean;
}

export function LinkButton({ label, onPress, disabled }: LinkButtonProps) {
  return (
    <Pressable
      accessibilityRole="link"
      onPress={onPress}
      disabled={disabled}
      style={styles.button}
    >
      <Text style={styles.label}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
    marginTop: 12,
  },
  label: {
    color: colors.primary,
    fontWeight: "600",
  },
});
