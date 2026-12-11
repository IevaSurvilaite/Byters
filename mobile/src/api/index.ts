import { appConfig } from "../config";
import type { ChatApi } from "./chatApi";
import { createHttpApi } from "./client";
import { createMockApi } from "./mockApi";

export interface ApiDependencies {
  getAccessToken: () => string | null;
  onUnauthorized: () => void;
}

export function createApi(dependencies: ApiDependencies): ChatApi {
  if (appConfig.useMockApi) {
    return createMockApi(appConfig.messagePageSize);
  }

  return createHttpApi({
    baseUrl: appConfig.apiBaseUrl,
    prefix: appConfig.apiPrefix,
    timeoutMs: appConfig.requestTimeoutMs,
    ...dependencies,
  });
}

export type { ChatApi, ConversationRef } from "./chatApi";
