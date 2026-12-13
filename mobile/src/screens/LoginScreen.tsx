import { useRef } from "react";
import { StyleSheet, Text } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useAuth } from "../auth/AuthContext";
import { useLoginForm } from "../auth/useLoginForm";
import { appConfig } from "../config";
import { text } from "../translations";
import { AuthLayout } from "../components/AuthLayout";
import { FormError } from "../components/FormError";
import { LinkButton } from "../components/LinkButton";
import { PrimaryButton } from "../components/PrimaryButton";
import { TextField, emailInputProps, type TextInputHandle } from "../components/TextField";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "Login">;

export function LoginScreen({ navigation }: Props) {
  const { sessionExpired } = useAuth();
  const { formError, isSubmitting, bind, submit } = useLoginForm((email) =>
    navigation.navigate("CheckEmail", { email, reason: "notVerified" }),
  );
  const passwordRef = useRef<TextInputHandle>(null);
  const banner = formError ?? (sessionExpired ? text.auth.sessionExpired : undefined);

  return (
    <AuthLayout title={text.auth.loginTitle}>
      <FormError message={banner} />
      <TextField
        {...emailInputProps}
        {...bind("email")}
        label={text.auth.email}
        returnKeyType="next"
        onSubmitEditing={() => passwordRef.current?.focus()}
      />
      <TextField
        {...bind("password")}
        ref={passwordRef}
        kind="password"
        label={text.auth.password}
        autoComplete="current-password"
        textContentType="password"
        returnKeyType="done"
        onSubmitEditing={() => void submit()}
      />
      <PrimaryButton title={text.auth.loginButton} onPress={() => void submit()} loading={isSubmitting} />
      <LinkButton
        label={text.auth.toRegister}
        onPress={() => navigation.navigate("Register")}
        disabled={isSubmitting}
      />
      {appConfig.useMockApi && <Text style={styles.mockNote}>{text.auth.mockModeNote}</Text>}
    </AuthLayout>
  );
}

const styles = StyleSheet.create({
  mockNote: {
    marginTop: 16,
    color: colors.muted,
    textAlign: "center",
  },
});
