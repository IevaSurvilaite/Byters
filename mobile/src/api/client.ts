const configuredApiUrl = process.env.EXPO_PUBLIC_API_URL?.trim();

export function getApiBaseUrl(): string {
  if (!configuredApiUrl) {
    throw new Error(
      "EXPO_PUBLIC_API_URL is missing. Set it in mobile/.env to the API's LAN address.",
    );
  }

  return configuredApiUrl.replace(/\/+$/, "");
}

export async function checkApiHealth(): Promise<void> {
  const response = await fetch(`${getApiBaseUrl()}/health`);
  if (!response.ok) {
    throw new Error(`API health check failed with HTTP ${response.status}.`);
  }
}
