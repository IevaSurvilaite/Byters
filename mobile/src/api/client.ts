import { ApiError } from "./apiError";
import { appendFile, downloadAndOpen } from "./attachmentFiles";
import type { ChatApi } from "./chatApi";
import type {
  ApiErrorBody,
  Channel,
  ChannelMember,
  ChannelPage,
  ChatMessage,
  ConversationPage,
  ConversationRef,
  DirectConversation,
  MessagePage,
  MessageResponse,
  SendMessageRequest,
  Session,
  UserPage,
} from "./types";

export interface HttpApiOptions {
  baseUrl: string;
  prefix: string;
  timeoutMs: number;
  getAccessToken: () => string | null;
  onUnauthorized: () => void;
}

type HttpMethod = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

interface RequestOptions {
  method?: HttpMethod;
  body?: unknown;
  query?: Record<string, string | number | undefined>;
  authenticated?: boolean;
  /** Overrides the usual request timeout, e.g. for file uploads. */
  timeoutMs?: number;
}

const MISSING_BASE_URL =
  "EXPO_PUBLIC_API_URL is missing. Set it in mobile/.env to the API address.";

function buildQuery(query: RequestOptions["query"]): string {
  const parts = Object.entries(query ?? {})
    .filter(([, value]) => value !== undefined && value !== "")
    .map(([key, value]) => `${encodeURIComponent(key)}=${encodeURIComponent(String(value))}`);

  return parts.length > 0 ? `?${parts.join("&")}` : "";
}

function encodeBody(body: unknown): { payload?: BodyInit; contentType?: string } {
  if (body === undefined) {
    return {};
  }
  // fetch sets the multipart boundary itself, so no content type here.
  if (body instanceof FormData) {
    return { payload: body };
  }
  return { payload: JSON.stringify(body), contentType: "application/json" };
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

function toServerError(status: number, data: unknown): ApiError {
  const body = isApiErrorBody(data) ? data : undefined;
  return new ApiError("server", body?.message ?? `HTTP ${status}`, {
    status,
    code: body?.error,
    details: body?.details,
  });
}

function messagesPath(conversation: ConversationRef): string {
  return conversation.type === "direct"
    ? `/conversations/${conversation.id}/messages`
    : `/channels/${conversation.id}/messages`;
}

/** The server takes messages as multipart/form-data, with at most one file. */
function toFormData(body: SendMessageRequest): FormData {
  const form = new FormData();
  form.append("client_message_id", body.client_message_id);
  form.append("content", body.content);
  if (body.file) appendFile(form, body.file);
  return form;
}

/** Uploading up to 10 MB over phone Wi-Fi can take longer than an ordinary request. */
const UPLOAD_TIMEOUT_MS = 120_000;

export function createHttpApi(options: HttpApiOptions): ChatApi {
  async function send(url: string, init: RequestInit, timeoutMs = options.timeoutMs): Promise<Response> {
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), timeoutMs);
    try {
      return await fetch(url, { ...init, signal: controller.signal });
    } catch (error) {
      if (controller.signal.aborted) {
        throw new ApiError("timeout", "Request timed out.");
      }
      throw new ApiError("network", error instanceof Error ? error.message : "Network error.");
    } finally {
      clearTimeout(timeout);
    }
  }

  async function request<T>(path: string, requestOptions: RequestOptions = {}): Promise<T> {
    if (!options.baseUrl) {
      throw new Error(MISSING_BASE_URL);
    }

    const { method = "GET", body, query, authenticated = true, timeoutMs } = requestOptions;
    const { payload, contentType } = encodeBody(body);
    const token = authenticated ? options.getAccessToken() : null;
    const headers: Record<string, string> = { Accept: "application/json" };
    if (contentType) headers["Content-Type"] = contentType;
    if (token) headers.Authorization = `Bearer ${token}`;

    const url = `${options.baseUrl}${options.prefix}${path}${buildQuery(query)}`;
    const response = await send(url, { method, headers, body: payload }, timeoutMs);
    if (response.status === 204) {
      return undefined as T;
    }

    const responseText = await response.text();
    const data = responseText ? safeJsonParse(responseText) : undefined;
    if (!response.ok) {
      if (response.status === 401 && token) options.onUnauthorized();
      throw toServerError(response.status, data);
    }
    return data as T;
  }

  return {
    login: (body) =>
      request<Session>("/auth/login", { method: "POST", body, authenticated: false }),
    register: (body) =>
      request<MessageResponse>("/auth/register", { method: "POST", body, authenticated: false }),
    resendVerification: (email) =>
      request<MessageResponse>("/auth/resend-verification", {
        method: "POST",
        body: { email },
        authenticated: false,
      }),
    verifyEmail: (token) =>
      request<Session>("/auth/verify-email", { query: { token }, authenticated: false }),
    logout: () => request<void>("/auth/logout", { method: "POST" }),
    deleteAccount: () => request<void>("/users/me", { method: "DELETE" }),
    searchUsers: (query) => request<UserPage>("/users", { query: { query } }),
    getConversations: (cursor) =>
      request<ConversationPage>("/conversations", { query: { cursor } }),
    createDirectConversation: (userId) =>
      request<DirectConversation>("/conversations/direct", {
        method: "POST",
        body: { user_id: userId },
      }),
    listChannels: (cursor) => request<ChannelPage>("/channels", { query: { cursor } }),
    createChannel: (body) => request<Channel>("/channels", { method: "POST", body }),
    getChannel: (channelId) => request<Channel>(`/channels/${channelId}`),
    joinChannel: (channelId) =>
      request<ChannelMember>(`/channels/${channelId}/join`, { method: "POST" }),
    leaveChannel: (channelId) =>
      request<void>(`/channels/${channelId}/leave`, { method: "POST" }),
    listChannelMembers: (channelId) =>
      request<ChannelMember[]>(`/channels/${channelId}/members`),
    removeChannelMember: (channelId, userId) =>
      request<void>(`/channels/${channelId}/members/${userId}`, { method: "DELETE" }),
    addChannelMember: (channelId, userId) =>
      request<ChannelMember>(`/channels/${channelId}/members`, { method: "POST", body: { user_id: userId } }),
    transferChannelOwnership: (channelId, userId) =>
      request<ChannelMember>(`/channels/${channelId}/owner`, { method: "PUT", body: { user_id: userId } }),
    getMessages: (conversation, query = {}) =>
      request<MessagePage>(messagesPath(conversation), { query: { ...query } }),
    sendMessage: (conversation, body) =>
      request<ChatMessage>(messagesPath(conversation), {
        method: "POST",
        body: toFormData(body),
        timeoutMs: body.file ? UPLOAD_TIMEOUT_MS : undefined,
      }),
    openAttachment: (attachment) => {
      if (!options.baseUrl) throw new Error(MISSING_BASE_URL);
      return downloadAndOpen(`${options.baseUrl}${attachment.download_url}`, options.getAccessToken(), attachment);
    },
    editMessage: (messageId, content) =>
      request<ChatMessage>(`/messages/${messageId}`, { method: "PATCH", body: { content } }),
    deleteMessage: (messageId) => request<void>(`/messages/${messageId}`, { method: "DELETE" }),
  };
}
