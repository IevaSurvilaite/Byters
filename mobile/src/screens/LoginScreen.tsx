import { useRef, useState } from "react";
import { Pressable, StyleSheet, Text } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useAuth } from "../auth/AuthContext";
import { validateEmail, validatePassword } from "../auth/validation";
import { getErrorMessage, getFieldErrors } from "../api/errors";
import { AuthLayout } from "../components/AuthLayout";
import { FormError } from "../components/FormError";
import { PrimaryButton } from "../components/PrimaryButton";
import { TextField, type TextInputHandle } from "../components/TextField";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "Login">;

interface FieldErrors {
  email?: string;
  password?: string;
}

export function LoginScreen({ navigation }: Props) {
  const { login, signIn } = useAuth();
  const passwordRef = useRef<TextInputHandle>(null);

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string>();
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async () => {
    const errors: FieldErrors = {
      email: validateEmail(email),
      password: password ? undefined : validatePassword(password),
    };
    setFieldErrors(errors);
    setFormError(undefined);

    if (errors.email || errors.password) {
      return;
    }

    setIsSubmitting(true);
    try {
      await login(email, password);
    } catch (error) {
      setFormError(getErrorMessage(error));
      setFieldErrors(getFieldErrors(error));
      setIsSubmitting(false);
    }
  };

  const signInForTesting = () =>
    signIn({
      access_token: "dev-token",
      token_type: "Bearer",
      expires_at: new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString(),
      user: {
        id: 1,
        email: "test@linkspace.lt",
        display_name: "Testas",
        created_at: new Date().toISOString(),
      },
    });

  return (
    <AuthLayout title="Prisijungimas">
      <FormError message={formError} />

      <TextField
        label="El. paštas"
        value={email}
        onChangeText={(value) => {
          setEmail(value);
          setFieldErrors((errors) => ({ ...errors, email: undefined }));
        }}
        error={fieldErrors.email}
        placeholder="vardas@pavyzdys.lt"
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        textContentType="emailAddress"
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
          setFieldErrors((errors) => ({ ...errors, password: undefined }));
        }}
        error={fieldErrors.password}
        isPassword
        autoCapitalize="none"
        autoComplete="current-password"
        textContentType="password"
        returnKeyType="done"
        onSubmitEditing={() => void handleSubmit()}
        editable={!isSubmitting}
      />

      <PrimaryButton
        title="Prisijungti"
        onPress={() => void handleSubmit()}
        loading={isSubmitting}
      />

      <Pressable
        accessibilityRole="link"
        onPress={() => navigation.navigate("Register")}
        disabled={isSubmitting}
        style={styles.linkButton}
      >
        <Text style={styles.linkText}>Neturi paskyros? Registruokis</Text>
      </Pressable>

      {__DEV__ && (
        <Pressable
          accessibilityRole="button"
          onPress={() => void signInForTesting()}
          style={styles.linkButton}
        >
          <Text style={styles.devText}>Bandomasis prisijungimas (be serverio)</Text>
        </Pressable>
      )}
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
  devText: {
    color: colors.muted,
    textDecorationLine: "underline",
  },
});
