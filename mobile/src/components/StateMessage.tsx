import { Feather } from "@expo/vector-icons";
import { ActivityIndicator, StyleSheet, Text, View } from "react-native";
import { PrimaryButton } from "./PrimaryButton";
import { colors } from "../theme";

interface StateMessageProps {
  /** Large gray icon above the title, used for empty states. */
  icon?: keyof typeof Feather.glyphMap;
  loading?: boolean;
  title?: string;
  description?: string;
  actionLabel?: string;
  onAction?: () => void;
}

export function StateMessage({
  icon,
  loading,
  title,
  description,
  actionLabel,
  onAction,
}: StateMessageProps) {
  return (
    <View style={styles.container}>
      {loading && <ActivityIndicator color={colors.primary} size="large" />}
      {icon && !loading && <Feather name={icon} size={44} color={colors.emptyIcon} style={styles.icon} />}
      {title && <Text style={styles.title}>{title}</Text>}
      {description && <Text style={styles.description}>{description}</Text>}
      {actionLabel && onAction && (
        <View style={styles.action}>
          <PrimaryButton title={actionLabel} onPress={onAction} />
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 32,
  },
  icon: {
    marginBottom: 12,
  },
  title: {
    color: colors.title,
    fontSize: 18,
    fontWeight: "600",
    textAlign: "center",
  },
  description: {
    marginTop: 8,
    color: colors.muted,
    textAlign: "center",
  },
  action: {
    marginTop: 20,
  },
});
