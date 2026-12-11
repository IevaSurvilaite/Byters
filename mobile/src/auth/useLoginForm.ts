import { useAuth } from "./AuthContext";
import { useAuthForm } from "./useAuthForm";
import { validateEmail, validateLoginPassword } from "./validation";

export function useLoginForm() {
  const { login } = useAuth();

  return useAuthForm({
    initialValues: { email: "", password: "" },
    validate: (values) => ({
      email: validateEmail(values.email),
      password: validateLoginPassword(values.password),
    }),
    submitValues: (values) => login(values.email, values.password),
  });
}
