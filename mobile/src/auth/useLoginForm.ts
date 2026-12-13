import { ApiError } from "../api/apiError";
import { useAuth } from "./AuthContext";
import { useAuthForm } from "./useAuthForm";
import { validateEmail, validateLoginPassword } from "./validation";

export function useLoginForm(onEmailNotVerified: (email: string) => void) {
  const { login } = useAuth();

  return useAuthForm({
    initialValues: { email: "", password: "" },
    validate: (values) => ({
      email: validateEmail(values.email),
      password: validateLoginPassword(values.password),
    }),
    submitValues: async (values) => {
      try {
        await login(values.email, values.password);
      } catch (error) {
        if (error instanceof ApiError && error.code === "EMAIL_NOT_VERIFIED") {
          onEmailNotVerified(values.email.trim());
          return;
        }
        throw error;
      }
    },
  });
}
