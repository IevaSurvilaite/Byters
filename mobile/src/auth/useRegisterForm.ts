import { ApiError } from "../api/apiError";
import { useAuth } from "./AuthContext";
import { useAuthForm } from "./useAuthForm";
import {
  validateDisplayName,
  validateEmail,
  validatePassword,
  validatePasswordConfirmation,
} from "./validation";

export type RegistrationOutcome = "sent" | "deliveryFailed";

export function useRegisterForm(onRegistered: (email: string, outcome: RegistrationOutcome) => void) {
  const { register } = useAuth();

  return useAuthForm({
    initialValues: { email: "", display_name: "", password: "", passwordConfirmation: "" },
    validate: (values) => ({
      email: validateEmail(values.email),
      display_name: validateDisplayName(values.display_name),
      password: validatePassword(values.password),
      passwordConfirmation: validatePasswordConfirmation(
        values.password,
        values.passwordConfirmation,
      ),
    }),
    submitValues: async ({ email, display_name, password }) => {
      try {
        await register({ email, display_name, password });
        onRegistered(email.trim(), "sent");
      } catch (error) {
        // The server creates the account before sending the email, so a delivery
        // failure still means the user should verify (and resend) rather than retry.
        if (error instanceof ApiError && error.code === "EMAIL_DELIVERY_FAILED") {
          onRegistered(email.trim(), "deliveryFailed");
          return;
        }
        throw error;
      }
    },
  });
}
