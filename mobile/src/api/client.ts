import { ApiError } from "./apiError";
import type { ChatApi, ConversationRef } from "./chatApi";
import type {
  ApiErrorBody,
  ConversationPage,
  DirectConversation,
  Message,
  MessagePage,
  SendMessageRequest,
  Session,
  User,
  UserPage,
} from "./types";

const configuredApiUrl = process.env.EXPO_PUBLIC_API_URL?.trim();
const API_PREFIX = "/api/v1";
const REQUEST_TIMEOUT_MS = 15000;

let accessToken: string | null = null;
let onUnauthorized: (() => void) | null = null;

export function setAccessToken(token: string | null): void {
  accessToken = token;
}

export function setUnauthorizedHandler(handler: (() => void) | null): void {
  onUnauthorized = handler;
}

export function getApiBaseUrl(): string {
  if (!configuredApiUrl) {
    throw new Error(
      "EXPO_PUBLIC_API_URL is missing. Set it in mobile/.env to the API's LAN address.",
    );
  }

  return configuredApiUrl.replace(/\/+$/, "");
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  query?: Record<string, string | number | undefined>;
  authenticated?: boolean;
}

function buildQuery(query: RequestOptions["query"]): string {
  if (!query) {
    return "";
  }

  const parts = Object.entries(query)
    .filter(([, value]) => value !== undefined && value !== "")
    .map(
      ([key, value]) =>
        `${encodeURIComponent(key)}=${encodeURIComponent(String(value))}`,
    );

  return parts.length > 0 ? `?${parts.join("&")}` : "";
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = "GET", body, query, authenticated = true } = options;
  const headers: Record<string, string> = { Accept: "application/json" };
  let payload: BodyInit | undefined;

  if (body instanceof FormData) {
    payload = body;
  } else if (body !== undefined) {
    headers["Content-Type"] = "application/json";
    payload = JSON.stringify(body);
  }

  if (authenticated && accessToken) {
    headers.Authorization = `Bearer ${accessToken}`;
  }

  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);

  let response: Response;
  try {
    response = await fetch(
      `${getApiBaseUrl()}${API_PREFIX}${path}${buildQuery(query)}`,
      { method, headers, body: payload, signal: controller.signal },
    );
  } catch (error) {
    if (controller.signal.aborted) {
      throw new ApiError("timeout", "Request timed out.");
    }
    throw new ApiError(
      "network",
      error instanceof Error ? error.message : "Network request failed.",
    );
  } finally {
    clearTimeout(timeout);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  const data: unknown = text ? safeJsonParse(text) : undefined;

  if (!response.ok) {
    const errorBody = isApiErrorBody(data) ? data : undefined;

    if (response.status === 401 && authenticated && accessToken) {
      onUnauthorized?.();
    }

    throw new ApiError("server", errorBody?.message ?? `HTTP ${response.status}`, {
      status: response.status,
      code: errorBody?.error,
      details: errorBody?.details,
    });
  }

  return data as T;
}

function safeJsonParse(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return undefined;
  }
}

function isApiErrorBody(value: unknown): value is ApiErrorBody {
  return (
    typeof value === "object" &&
    value !== null &&
    typeof (value as ApiErrorBody).error === "string" &&
    typeof (value as ApiErrorBody).message === "string"
  );
}

function messagesPath(conversation: ConversationRef): string {
  return conversation.type === "direct"
    ? `/conversations/${conversation.id}/messages`
    : `/channels/${conversation.id}/messages`;
}

export async function checkApiHealth(): Promise<void> {
  const response = await fetch(`${getApiBaseUrl()}/health`);
  if (!response.ok) {
    throw new Error(`API health check failed with HTTP ${response.status}.`);
  }
}

export const httpApi: ChatApi = {
  login: (body) =>
    request<Session>("/auth/login", { method: "POST", body, authenticated: false }),

  register: (body) =>
    request<User>("/auth/register", { method: "POST", body, authenticated: false }),

  logout: () => request<void>("/auth/logout", { method: "POST" }),

  getConversations: (cursor) =>
    request<ConversationPage>("/conversations", { query: { cursor } }),

  searchUsers: (query) => request<UserPage>("/users", { query: { query } }),

  createDirectConversation: (userId) =>
    request<DirectConversation>("/conversations/direct", {
      method: "POST",
      body: { user_id: userId },
    }),

  getMessages: (conversation, query = {}) =>
    request<MessagePage>(messagesPath(conversation), {
      query: {
        before_seq: query.before_seq,
        after_seq: query.after_seq,
        limit: query.limit,
      },
    }),

  sendMessage: (conversation, body: SendMessageRequest) => {
    const form = new FormData();
    form.append("client_message_id", body.client_message_id);
    if (body.content !== undefined) {
      form.append("content", body.content);
    }
    if (body.file) {
      form.append("file", body.file as unknown as Blob);
    }
    return request<Message>(messagesPath(conversation), { method: "POST", body: form });
  },

  editMessage: (messageId, content) =>
    request<Message>(`/messages/${messageId}`, { method: "PATCH", body: { content } }),

  deleteMessage: (messageId) =>
    request<void>(`/messages/${messageId}`, { method: "DELETE" }),
};
