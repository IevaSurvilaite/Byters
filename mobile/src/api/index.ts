import type { ChatApi } from "./chatApi";
import { httpApi } from "./client";
import { mockApi } from "./mockApi";

export const isMockApi = process.env.EXPO_PUBLIC_USE_MOCK_API === "true";

export const api: ChatApi = isMockApi ? mockApi : httpApi;

export { setAccessToken, setUnauthorizedHandler } from "./client";
export type { ConversationRef } from "./chatApi";
