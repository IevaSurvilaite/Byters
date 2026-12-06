import { useRef, useState } from "react";
import { Pressable, StyleSheet, Text } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useAuth } from "../auth/AuthContext";
import {
  DISPLAY_NAME_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
  validateDisplayName,
  validateEmail,
  validatePassword,
  validatePasswordConfirmation,
} from "../auth/validation";
import { getErrorMessage, getFieldErrors } from "../api/errors";
import { AuthLayout } from "../components/AuthLayout";
import { FormError } from "../components/FormError";
import { PrimaryButton } from "../components/PrimaryButton";
import { TextField, type TextInputHandle } from "../components/TextField";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "Register">;

interface FieldErrors {
  email?: string;
  display_name?: string;
  password?: string;
  passwordConfirmation?: string;
}

export function RegisterScreen({ navigation }: Props) {
  const { register } = useAuth();
  const displayNameRef = useRef<TextInputHandle>(null);
  const passwordRef = useRef<TextInputHandle>(null);
  const confirmationRef = useRef<TextInputHandle>(null);

  const [email, setEmail] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [password, setPassword] = useState("");
  const [passwordConfirmation, setPasswordConfirmation] = useState("");
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string>();
  const [isSubmitting, setIsSubmitting] = useState(false);

  const clearFieldError = (field: keyof FieldErrors) =>
    setFieldErrors((errors) => ({ ...errors, [field]: undefined }));

  const handleSubmit = async () => {
    const errors: FieldErrors = {
      email: validateEmail(email),
      display_name: validateDisplayName(displayName),
      password: validatePassword(password),
      passwordConfirmation: validatePasswordConfirmation(password, passwordConfirmation),
    };
    setFieldErrors(errors);
    setFormError(undefined);

    if (Object.values(errors).some(Boolean)) {
      return;
    }

    setIsSubmitting(true);
    try {
      await register({ email, display_name: displayName, password });
    } catch (error) {
      setFormError(getErrorMessage(error));
      setFieldErrors(getFieldErrors(error));
      setIsSubmitting(false);
    }
  };

  return (
    <AuthLayout title="Registracija">
      <FormError message={formError} />

      <TextField
        label="El. paštas"
        value={email}
        onChangeText={(value) => {
          setEmail(value);
          clearFieldError("email");
        }}
        error={fieldErrors.email}
        placeholder="vardas@pavyzdys.lt"
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        textContentType="emailAddress"
        returnKeyType="next"
        onSubmitEditing={() => displayNameRef.current?.focus()}
        editable={!isSubmitting}
      />

      <TextField
        ref={displayNameRef}
        label="Rodomas vardas"
        value={displayName}
        onChangeText={(value) => {
          setDisplayName(value);
          clearFieldError("display_name");
        }}
        error={fieldErrors.display_name}
        hint={`2–${DISPLAY_NAME_MAX_LENGTH} simbolių`}
        maxLength={DISPLAY_NAME_MAX_LENGTH}
        autoComplete="name"
        textContentType="name"
        returnKeyType="next"
        onSubmitEditing={() => passwordRef.current?.focus()}
        editable={!isSubmitting}
      />

      <TextField
        ref={passwordRef}
        label="Slaptažodis"
        value={password}
        onChangeText={(value) => {
          setPassword(value);
          clearFieldError("password");
        }}
        error={fieldErrors.password}
        hint={`Bent ${PASSWORD_MIN_LENGTH} simboliai`}
        isPassword
        autoCapitalize="none"
        autoComplete="new-password"
        textContentType="newPassword"
        returnKeyType="next"
        onSubmitEditing={() => confirmationRef.current?.focus()}
        editable={!isSubmitting}
      />

      <TextField
        ref={confirmationRef}
        label="Pakartok slaptažodį"
        value={passwordConfirmation}
        onChangeText={(value) => {
          setPasswordConfirmation(value);
          clearFieldError("passwordConfirmation");
        }}
        error={fieldErrors.passwordConfirmation}
        isPassword
        autoCapitalize="none"
        autoComplete="new-password"
        textContentType="newPassword"
        returnKeyType="done"
        onSubmitEditing={() => void handleSubmit()}
        editable={!isSubmitting}
      />

      <PrimaryButton
        title="Registruotis"
        onPress={() => void handleSubmit()}
        loading={isSubmitting}
      />

      <Pressable
        accessibilityRole="link"
        onPress={() => navigation.navigate("Login")}
        disabled={isSubmitting}
        style={styles.linkButton}
      >
        <Text style={styles.linkText}>Jau turi paskyrą? Prisijunk</Text>
      </Pressable>
    </AuthLayout>
  );
}

const styles = StyleSheet.create({
  linkButton: {
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
    marginTop: 12,
  },
  linkText: {
    color: colors.primary,
    fontWeight: "600",
  },
});
