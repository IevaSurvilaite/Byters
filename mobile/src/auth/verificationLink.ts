import { Platform } from "react-native";

// The verification email links to the web build (Auth:EmailVerificationBaseUrl),
// e.g. http://<host>:8081/?token=..., so only the web build reads the token.
function currentUrl(): URL | null {
  if (Platform.OS !== "web" || typeof window === "undefined") {
    return null;
  }
  return new URL(window.location.href);
}

export function readVerificationTokenFromUrl(): string | null {
  return currentUrl()?.searchParams.get("token") || null;
}

export function removeVerificationTokenFromUrl(): void {
  const url = currentUrl();
  if (!url || !url.searchParams.has("token")) {
    return;
  }
  url.searchParams.delete("token");
  window.history.replaceState({}, "", `${url.pathname}${url.search}${url.hash}`);
}
