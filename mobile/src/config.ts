const rawApiUrl = process.env.EXPO_PUBLIC_API_URL?.trim() ?? "";

export const appConfig = {
  apiBaseUrl: rawApiUrl.replace(/\/+$/, ""),
  apiPrefix: "/api/v1",
  hubPath: "/hubs/chat",
  useMockApi: process.env.EXPO_PUBLIC_USE_MOCK_API === "true",
  requestTimeoutMs: 15000,
  messagePageSize: 30,
  messageMaxLength: 4000,
  messageCounterThreshold: 3800,
} as const;
