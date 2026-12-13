import { useEffect, useRef, useState } from "react";
import { useApi } from "../auth/AuthContext";
import { removeVerificationTokenFromUrl } from "../auth/verificationLink";
import { getErrorMessage } from "../api/errors";
import { text } from "../translations";
import { AuthLayout } from "../components/AuthLayout";
import { LinkButton } from "../components/LinkButton";
import { StateMessage } from "../components/StateMessage";

type VerifyState =
  | { kind: "verifying" }
  | { kind: "verified" }
  | { kind: "failed"; message: string };

interface Props {
  token: string;
  onDone: () => void;
}

// Shown in the browser when the user opens the link from the verification email.
// The account is confirmed here; the user then signs in from the Android app.
export function VerifyEmailScreen({ token, onDone }: Props) {
  const api = useApi();
  const [state, setState] = useState<VerifyState>({ kind: "verifying" });
  const requestedToken = useRef<string | null>(null);

  useEffect(() => {
    // Tokens are single-use, so never send the same one twice (e.g. StrictMode re-runs).
    if (requestedToken.current === token) {
      return;
    }
    requestedToken.current = token;

    api
      .verifyEmail(token)
      .then(() => setState({ kind: "verified" }))
      .catch((error: unknown) => setState({ kind: "failed", message: getErrorMessage(error) }))
      .finally(removeVerificationTokenFromUrl);
  }, [api, token]);

  return (
    <AuthLayout title={text.auth.verifyTitle}>
      {state.kind === "verifying" && <StateMessage loading description={text.auth.verifying} />}
      {state.kind === "verified" && (
        <StateMessage title={text.auth.verifiedTitle} description={text.auth.verifiedMessage} />
      )}
      {state.kind === "failed" && (
        <StateMessage title={text.auth.verifyFailedTitle} description={state.message} />
      )}
      {state.kind !== "verifying" && (
        <LinkButton label={text.auth.backToLogin} onPress={onDone} />
      )}
    </AuthLayout>
  );
}
