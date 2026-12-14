import { appConfig } from "../config";
import type { RealtimeClient } from "../realtime/realtimeClient";
import { createSignalRRealtime } from "../realtime/signalRRealtime";
import type { ChatApi } from "./chatApi";
import { createHttpApi } from "./client";

export interface BackendDependencies {
  getAccessToken: () => string | null;
  onUnauthorized: () => void;
}

export interface Backend {
  api: ChatApi;
  realtime: RealtimeClient;
}

export function createBackend(dependencies: BackendDependencies): Backend {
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
