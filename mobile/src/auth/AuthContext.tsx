import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import * as api from "../api/client";
import type { RegisterRequest, Session } from "../api/types";
import { clearSession, loadSession, saveSession } from "./sessionStorage";

type AuthStatus = "loading" | "signedOut" | "signedIn";

interface AuthContextValue {
  status: AuthStatus;
  session: Session | null;
  login: (email: string, password: string) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  signIn: (session: Session) => Promise<void>;
  signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>("loading");
  const [session, setSession] = useState<Session | null>(null);

  useEffect(() => {
    let cancelled = false;

    loadSession()
      .catch(() => null)
      .then((stored) => {
        if (cancelled) {
          return;
        }
        setSession(stored);
        setStatus(stored ? "signedIn" : "signedOut");
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const signIn = useCallback(async (newSession: Session) => {
    await saveSession(newSession);
    setSession(newSession);
    setStatus("signedIn");
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const newSession = await api.login({ email: email.trim(), password });
      await signIn(newSession);
    },
    [signIn],
  );

  const register = useCallback(
    async (data: RegisterRequest) => {
      const email = data.email.trim();
      await api.register({
        email,
        display_name: data.display_name.trim(),
        password: data.password,
      });
      await login(email, data.password);
    },
    [login],
  );

  const signOut = useCallback(async () => {
    const token = session?.access_token;
    if (token) {
      api.logout(token).catch(() => undefined);
    }
    await clearSession();
    setSession(null);
    setStatus("signedOut");
  }, [session]);

  const value = useMemo(
    () => ({ status, session, login, register, signIn, signOut }),
    [status, session, login, register, signIn, signOut],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used inside AuthProvider.");
  }
  return context;
}
