import { useRef } from "react";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useRegisterForm } from "../auth/useRegisterForm";
import {
  DISPLAY_NAME_MAX_LENGTH,
  DISPLAY_NAME_MIN_LENGTH,
  PASSWORD_MIN_LENGTH,
} from "../auth/validation";
import { text } from "../translations";
import { AuthLayout } from "../components/AuthLayout";
import { FormError } from "../components/FormError";
import { LinkButton } from "../components/LinkButton";
import { PrimaryButton } from "../components/PrimaryButton";
import { TextField, emailInputProps, type TextInputHandle } from "../components/TextField";

type Props = NativeStackScreenProps<AuthStackParamList, "Register">;

export function RegisterScreen({ navigation }: Props) {
  const { formError, isSubmitting, bind, submit } = useRegisterForm((email, outcome) =>
    navigation.navigate("CheckEmail", {
      email,
      reason: outcome === "deliveryFailed" ? "deliveryFailed" : "sent",
    }),
  );
  const nameRef = useRef<TextInputHandle>(null);
  const passwordRef = useRef<TextInputHandle>(null);
  const confirmationRef = useRef<TextInputHandle>(null);

  return (
    <AuthLayout title={text.auth.registerTitle}>
      <FormError message={formError} />
      <TextField
        {...emailInputProps}
        {...bind("email")}
        label={text.auth.email}
        returnKeyType="next"
        onSubmitEditing={() => nameRef.current?.focus()}
      />
      <TextField
        {...bind("display_name")}
        ref={nameRef}
        label={text.auth.displayName}
        hint={text.auth.displayNameHint(DISPLAY_NAME_MIN_LENGTH, DISPLAY_NAME_MAX_LENGTH)}
        maxLength={DISPLAY_NAME_MAX_LENGTH}
        autoComplete="name"
        returnKeyType="next"
        onSubmitEditing={() => passwordRef.current?.focus()}
      />
      <TextField
        {...bind("password")}
        ref={passwordRef}
        kind="password"
        label={text.auth.password}
        hint={text.auth.passwordHint(PASSWORD_MIN_LENGTH)}
        autoComplete="new-password"
        returnKeyType="next"
        onSubmitEditing={() => confirmationRef.current?.focus()}
      />
      <TextField
        {...bind("passwordConfirmation")}
        ref={confirmationRef}
        kind="password"
        label={text.auth.passwordRepeat}
        autoComplete="new-password"
        returnKeyType="done"
        onSubmitEditing={() => void submit()}
      />
      <PrimaryButton title={text.auth.registerButton} onPress={() => void submit()} loading={isSubmitting} />
      <LinkButton
        label={text.auth.toLogin}
        onPress={() => navigation.navigate("Login")}
        disabled={isSubmitting}
      />
    </AuthLayout>
  );
}
