import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import type { Session } from "../api/types";
import { clearSession, loadSession, saveSession } from "./sessionStorage";

type AuthStatus = "loading" | "signedOut" | "signedIn";

interface AuthContextValue {
  status: AuthStatus;
  session: Session | null;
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

  const signOut = useCallback(async () => {
    await clearSession();
    setSession(null);
    setStatus("signedOut");
  }, []);

  const value = useMemo(
    () => ({ status, session, signIn, signOut }),
    [status, session, signIn, signOut],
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
