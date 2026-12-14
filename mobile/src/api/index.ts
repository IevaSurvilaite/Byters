import { appConfig } from "../config";
import { createMockRealtime } from "../realtime/mockRealtime";
import type { RealtimeClient } from "../realtime/realtimeClient";
import { createSignalRRealtime } from "../realtime/signalRRealtime";
import type { ChatApi } from "./chatApi";
import { createHttpApi } from "./client";
import { createMockApi } from "./mockApi";

export interface BackendDependencies {
  getAccessToken: () => string | null;
  onUnauthorized: () => void;
}

export interface Backend {
  api: ChatApi;
  realtime: RealtimeClient;
}

export function createBackend(dependencies: BackendDependencies): Backend {
  if (appConfig.useMockApi) {
    const realtime = createMockRealtime();
    return { api: createMockApi(realtime), realtime };
  }

  return {
    api: createHttpApi({
      baseUrl: appConfig.apiBaseUrl,
      prefix: appConfig.apiPrefix,
      timeoutMs: appConfig.requestTimeoutMs,
      ...dependencies,
    }),
    realtime: createSignalRRealtime({
      hubUrl: `${appConfig.apiBaseUrl}${appConfig.hubPath}`,
      getAccessToken: dependencies.getAccessToken,
    }),
  };
}

export type { ChatApi } from "./chatApi";
export type { ConversationRef } from "./types";
