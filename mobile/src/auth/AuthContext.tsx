import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from "react";
import { createBackend, type ChatApi } from "../api";
import type { RealtimeClient } from "../realtime/realtimeClient";
import type { RegisterRequest, Session } from "../api/types";
import { clearSession, loadSession, saveSession } from "./sessionStorage";

type AuthStatus = "loading" | "signedOut" | "signedIn";

interface AuthContextValue {
  api: ChatApi;
  realtime: RealtimeClient;
  status: AuthStatus;
  session: Session | null;
  sessionExpired: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  signOut: () => Promise<void>;
  /** Deletes the account on the server, then signs out on this device. */
  deleteAccount: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

function useSessionState() {
  const [status, setStatus] = useState<AuthStatus>("loading");
  const [session, setSession] = useState<Session | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);
  const tokenRef = useRef<string | null>(null);
  const expireRef = useRef<() => void>(() => undefined);

  const applySession = useCallback((newSession: Session | null) => {
    tokenRef.current = newSession?.access_token ?? null;
    setSession(newSession);
    setStatus(newSession ? "signedIn" : "signedOut");
  }, []);

  useEffect(() => {
    expireRef.current = () => {
      void clearSession();
      applySession(null);
      setSessionExpired(true);
    };
  }, [applySession]);

  const { api, realtime } = useMemo(
    () =>
      createBackend({
        getAccessToken: () => tokenRef.current,
        onUnauthorized: () => expireRef.current(),
      }),
    [],
  );

  return { api, realtime, status, session, sessionExpired, setSessionExpired, applySession };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const { api, realtime, status, session, sessionExpired, setSessionExpired, applySession } =
    useSessionState();

  useEffect(() => {
    if (status !== "signedIn") return;
    realtime.start();
    return () => realtime.stop();
  }, [realtime, status]);

  useEffect(() => {
    let cancelled = false;
    loadSession()
      .catch(() => null)
      .then((stored) => !cancelled && applySession(stored));
    return () => {
      cancelled = true;
    };
  }, [applySession]);

  const login = useCallback(
    async (email: string, password: string) => {
      const newSession = await api.login({ email: email.trim(), password });
      await saveSession(newSession);
      setSessionExpired(false);
      applySession(newSession);
    },
    [api, applySession, setSessionExpired],
  );

  const register = useCallback(
    async ({ email, display_name, password }: RegisterRequest) => {
      await api.register({ email: email.trim(), display_name: display_name.trim(), password });
    },
    [api],
  );

  const signOut = useCallback(async () => {
    api.logout().catch(() => undefined);
    await clearSession();
    setSessionExpired(false);
    applySession(null);
  }, [api, applySession, setSessionExpired]);

  const deleteAccount = useCallback(async () => {
    await api.deleteAccount();
    await clearSession();
    setSessionExpired(false);
    applySession(null);
  }, [api, applySession, setSessionExpired]);

  const value = useMemo(
    () => ({ api, realtime, status, session, sessionExpired, login, register, signOut, deleteAccount }),
    [api, realtime, status, session, sessionExpired, login, register, signOut, deleteAccount],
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

export function useApi(): ChatApi {
  return useAuth().api;
}

export function useRealtime(): RealtimeClient {
  return useAuth().realtime;
}
