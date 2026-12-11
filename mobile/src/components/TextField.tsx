import { useState, type ComponentRef, type Ref } from "react";
import {
  Pressable,
  StyleSheet,
  Text,
  TextInput,
  View,
  type TextInputProps,
} from "react-native";
import { text } from "../translations";
import { colors } from "../theme";

export type TextInputHandle = ComponentRef<typeof TextInput>;
export type TextFieldKind = "text" | "password";

export const emailInputProps: TextInputProps = {
  autoCapitalize: "none",
  autoComplete: "email",
  keyboardType: "email-address",
  textContentType: "emailAddress",
  placeholder: text.auth.emailPlaceholder,
};

interface TextFieldProps extends TextInputProps {
  ref?: Ref<TextInputHandle>;
  label: string;
  error?: string;
  hint?: string;
  kind?: TextFieldKind;
}

function VisibilityToggle({ hidden, onToggle }: { hidden: boolean; onToggle: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={hidden ? text.auth.showPasswordLabel : text.auth.hidePasswordLabel}
      onPress={onToggle}
      style={styles.toggle}
    >
      <Text style={styles.toggleText}>
        {hidden ? text.auth.showPassword : text.auth.hidePassword}
      </Text>
    </Pressable>
  );
}

export function TextField({
  ref,
  label,
  error,
  hint,
  kind = "text",
  style,
  ...inputProps
}: TextFieldProps) {
  const [isHidden, setIsHidden] = useState(true);
  const isPassword = kind === "password";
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
          autoCapitalize={isPassword ? "none" : undefined}
          accessibilityLabel={label}
          {...inputProps}
        />
        {isPassword && (
          <VisibilityToggle hidden={isHidden} onToggle={() => setIsHidden((value) => !value)} />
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
