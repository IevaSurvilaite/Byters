import type { ReactNode } from "react";
import { StyleSheet, Text, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { colors } from "../theme";

interface AppHeaderProps {
  title: string;
  subtitle?: string;
  /** Shown on the right of the title row, e.g. a profile shortcut. */
  right?: ReactNode;
}

/** Deep violet header used on the main tabs. */
export function AppHeader({ title, subtitle, right }: AppHeaderProps) {
  const insets = useSafeAreaInsets();

  return (
    <View style={[styles.header, { paddingTop: insets.top + 14 }]}>
      <View style={styles.row}>
        <Text accessibilityRole="header" style={styles.title} numberOfLines={1}>
          {title}
        </Text>
        {right}
      </View>
      {subtitle ? <Text style={styles.subtitle}>{subtitle}</Text> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  header: {
    paddingHorizontal: 16,
    paddingBottom: 16,
    backgroundColor: colors.header,
  },
  row: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    minHeight: 32,
  },
  title: {
    flex: 1,
    color: colors.onHeader,
    fontSize: 22,
    fontWeight: "600",
  },
  subtitle: {
    marginTop: 4,
    color: colors.onHeaderSubtle,
    fontSize: 14,
  },
});
