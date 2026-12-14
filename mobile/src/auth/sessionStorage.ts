import { Platform } from "react-native";
import * as SecureStore from "expo-secure-store";
import type { Session } from "../api/types";

const SESSION_KEY = "linkspace.session";

/** SecureStore exists only on phones; the web build (for testing in a browser) uses localStorage. */
const storage = {
  get: (): Promise<string | null> =>
    Platform.OS === "web"
      ? Promise.resolve(globalThis.localStorage?.getItem(SESSION_KEY) ?? null)
      : SecureStore.getItemAsync(SESSION_KEY),
  set: async (value: string): Promise<void> => {
    if (Platform.OS === "web") globalThis.localStorage?.setItem(SESSION_KEY, value);
    else await SecureStore.setItemAsync(SESSION_KEY, value);
  },
  remove: async (): Promise<void> => {
    if (Platform.OS === "web") globalThis.localStorage?.removeItem(SESSION_KEY);
    else await SecureStore.deleteItemAsync(SESSION_KEY);
  },
};

export async function loadSession(): Promise<Session | null> {
  const raw = await storage.get();
  if (!raw) {
    return null;
  }

  try {
    const session = JSON.parse(raw) as Session;
    if (Date.parse(session.expires_at) <= Date.now()) {
      await clearSession();
      return null;
    }
    return session;
  } catch {
    await clearSession();
    return null;
  }
}

export async function saveSession(session: Session): Promise<void> {
  await storage.set(JSON.stringify(session));
}

export async function clearSession(): Promise<void> {
  await storage.remove();
}
