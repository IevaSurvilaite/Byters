import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { api, setAccessToken, setUnauthorizedHandler } from "../api";
import type { RegisterRequest, Session } from "../api/types";
import { clearSession, loadSession, saveSession } from "./sessionStorage";

type AuthStatus = "loading" | "signedOut" | "signedIn";

interface AuthContextValue {
  status: AuthStatus;
  session: Session | null;
  sessionExpired: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>("loading");
  const [session, setSession] = useState<Session | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const applySession = useCallback((newSession: Session | null) => {
    setAccessToken(newSession?.access_token ?? null);
    setSession(newSession);
    setStatus(newSession ? "signedIn" : "signedOut");
  }, []);

  useEffect(() => {
    let cancelled = false;

    loadSession()
      .catch(() => null)
      .then((stored) => {
        if (!cancelled) {
          applySession(stored);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [applySession]);

  useEffect(() => {
    setUnauthorizedHandler(() => {
      void clearSession();
      applySession(null);
      setSessionExpired(true);
    });

    return () => setUnauthorizedHandler(null);
  }, [applySession]);

  const login = useCallback(
    async (email: string, password: string) => {
      const newSession = await api.login({ email: email.trim(), password });
      await saveSession(newSession);
      setSessionExpired(false);
      applySession(newSession);
    },
    [applySession],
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
    api.logout().catch(() => undefined);
    await clearSession();
    setSessionExpired(false);
    applySession(null);
  }, [applySession]);

  const value = useMemo(
    () => ({ status, session, sessionExpired, login, register, signOut }),
    [status, session, sessionExpired, login, register, signOut],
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
