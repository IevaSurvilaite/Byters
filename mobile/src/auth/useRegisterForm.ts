import { useAuth } from "./AuthContext";
import { useAuthForm } from "./useAuthForm";
import {
  validateDisplayName,
  validateEmail,
  validatePassword,
  validatePasswordConfirmation,
} from "./validation";

export function useRegisterForm() {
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
    submitValues: ({ email, display_name, password }) =>
      register({ email, display_name, password }),
  });
}
