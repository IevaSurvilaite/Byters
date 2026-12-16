const rawApiUrl = process.env.EXPO_PUBLIC_API_URL?.trim() ?? "";

export const appConfig = {
  apiBaseUrl: rawApiUrl.replace(/\/+$/, ""),
  apiPrefix: "/api/v1",
  hubPath: "/hubs/chat",
  requestTimeoutMs: 15000,
  messageMaxLength: 4000,
  messageCounterThreshold: 3800,
  /** Same limit as the server (10 MiB), checked before uploading. */
  attachmentMaxBytes: 10 * 1024 * 1024,
} as const;
