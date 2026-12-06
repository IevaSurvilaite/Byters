import { StyleSheet, Text, View } from "react-native";
import { colors } from "../theme";

export function FormError({ message }: { message?: string }) {
  if (!message) {
    return null;
  }

  return (
    <View accessibilityRole="alert" style={styles.box}>
      <Text style={styles.text}>{message}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  box: {
    marginBottom: 16,
    padding: 12,
    borderRadius: 8,
    backgroundColor: "#FDECEC",
  },
  text: {
    color: colors.error,
  },
});
