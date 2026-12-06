import { useState, type ComponentRef, type Ref } from "react";
import {
  Pressable,
  StyleSheet,
  Text,
  TextInput,
  View,
  type TextInputProps,
} from "react-native";
import { colors } from "../theme";

export type TextInputHandle = ComponentRef<typeof TextInput>;

interface TextFieldProps extends TextInputProps {
  ref?: Ref<TextInputHandle>;
  label: string;
  error?: string;
  hint?: string;
  isPassword?: boolean;
}

export function TextField({
  ref,
  label,
  error,
  hint,
  isPassword,
  style,
  ...inputProps
}: TextFieldProps) {
  const [isHidden, setIsHidden] = useState(true);
  const hasError = Boolean(error);

  return (
    <View style={styles.wrapper}>
      <Text style={styles.label}>{label}</Text>
      <View style={[styles.inputRow, hasError && styles.inputRowError]}>
        <TextInput
          ref={ref}
          style={[styles.input, style]}
          placeholderTextColor={colors.muted}
          secureTextEntry={isPassword && isHidden}
          accessibilityLabel={label}
          {...inputProps}
        />
        {isPassword && (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={isHidden ? "Rodyti slaptažodį" : "Slėpti slaptažodį"}
            onPress={() => setIsHidden((hidden) => !hidden)}
            style={styles.toggle}
          >
            <Text style={styles.toggleText}>{isHidden ? "Rodyti" : "Slėpti"}</Text>
          </Pressable>
        )}
      </View>
      {hasError ? (
        <Text style={styles.error}>{error}</Text>
      ) : hint ? (
        <Text style={styles.hint}>{hint}</Text>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: {
    marginBottom: 16,
  },
  label: {
    marginBottom: 6,
    color: colors.text,
    fontSize: 14,
    fontWeight: "600",
  },
  inputRow: {
    flexDirection: "row",
    alignItems: "center",
    minHeight: 48,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 8,
    backgroundColor: colors.surface,
  },
  inputRowError: {
    borderWidth: 2,
    borderColor: colors.error,
  },
  input: {
    flex: 1,
    minHeight: 48,
    paddingHorizontal: 12,
    color: colors.text,
    fontSize: 16,
  },
  toggle: {
    minHeight: 48,
    minWidth: 48,
    justifyContent: "center",
    paddingHorizontal: 12,
  },
  toggleText: {
    color: colors.primary,
    fontWeight: "600",
  },
  error: {
    marginTop: 6,
    color: colors.error,
    fontSize: 13,
  },
  hint: {
    marginTop: 6,
    color: colors.muted,
    fontSize: 13,
  },
});
