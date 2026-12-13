import { useState } from "react";
import { StyleSheet, Text, View } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AuthStackParamList } from "../navigation/RootNavigator";
import { useApi } from "../auth/AuthContext";
import { getErrorMessage } from "../api/errors";
import { text } from "../translations";
import { AuthLayout } from "../components/AuthLayout";
import { FormError } from "../components/FormError";
import { LinkButton } from "../components/LinkButton";
import { PrimaryButton } from "../components/PrimaryButton";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AuthStackParamList, "CheckEmail">;

function introFor({ email, reason }: AuthStackParamList["CheckEmail"]): string {
  switch (reason) {
    case "notVerified":
      return text.auth.notVerifiedMessage(email);
    case "deliveryFailed":
      return text.auth.deliveryFailedMessage(email);
    default:
      return text.auth.checkEmailMessage(email);
  }
}

export function CheckEmailScreen({ navigation, route }: Props) {
  const api = useApi();
  const [isSending, setIsSending] = useState(false);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string>();

  const resend = async () => {
    setIsSending(true);
    setSent(false);
    setError(undefined);
    try {
      await api.resendVerification(route.params.email);
      setSent(true);
    } catch (requestError) {
      setError(getErrorMessage(requestError));
    } finally {
      setIsSending(false);
    }
  };

  return (
    <AuthLayout title={text.auth.checkEmailTitle}>
      <FormError message={error} />
      {sent && (
        <View accessibilityRole="alert" style={styles.notice}>
          <Text style={styles.noticeText}>{text.auth.resendSent}</Text>
        </View>
      )}
      <Text style={styles.intro}>{introFor(route.params)}</Text>
      <Text style={styles.hint}>{text.auth.checkSpamHint}</Text>
      <PrimaryButton title={text.auth.resendButton} onPress={() => void resend()} loading={isSending} />
      <LinkButton
        label={text.auth.backToLogin}
        onPress={() => navigation.navigate("Login")}
        disabled={isSending}
      />
    </AuthLayout>
  );
}

const styles = StyleSheet.create({
  intro: {
    color: colors.text,
    fontSize: 16,
    textAlign: "center",
  },
  hint: {
    marginTop: 8,
    marginBottom: 24,
    color: colors.muted,
    textAlign: "center",
  },
  notice: {
    marginBottom: 16,
    padding: 12,
    borderRadius: 8,
    backgroundColor: colors.warning,
  },
  noticeText: {
    color: colors.onWarning,
  },
});
