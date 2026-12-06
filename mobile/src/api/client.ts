import type {
  ApiErrorBody,
  ErrorCode,
  LoginRequest,
  RegisterRequest,
  Session,
  User,
} from "./types";

const configuredApiUrl = process.env.EXPO_PUBLIC_API_URL?.trim();
const API_PREFIX = "/api/v1";
const REQUEST_TIMEOUT_MS = 15000;

export function getApiBaseUrl(): string {
  if (!configuredApiUrl) {
    throw new Error(
      "EXPO_PUBLIC_API_URL is missing. Set it in mobile/.env to the API's LAN address.",
    );
  }

  return configuredApiUrl.replace(/\/+$/, "");
}

export type ApiErrorKind = "network" | "timeout" | "server";

export class ApiError extends Error {
  readonly kind: ApiErrorKind;
  readonly status?: number;
  readonly code?: ErrorCode;
  readonly details?: Record<string, string>;

  constructor(
    kind: ApiErrorKind,
    message: string,
    options: {
      status?: number;
      code?: ErrorCode;
      details?: Record<string, string>;
    } = {},
  ) {
    super(message);
    this.name = "ApiError";
    this.kind = kind;
    this.status = options.status;
    this.code = options.code;
    this.details = options.details;
  }
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  token?: string;
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = "GET", body, token } = options;
  const headers: Record<string, string> = { Accept: "application/json" };
  let payload: BodyInit | undefined;

  if (body instanceof FormData) {
    payload = body;
  } else if (body !== undefined) {
    headers["Content-Type"] = "application/json";
    payload = JSON.stringify(body);
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);

  let response: Response;
  try {
    response = await fetch(`${getApiBaseUrl()}${API_PREFIX}${path}`, {
      method,
      headers,
      body: payload,
      signal: controller.signal,
    });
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
    throw new ApiError(
      "server",
      errorBody?.message ?? `HTTP ${response.status}`,
      {
        status: response.status,
        code: errorBody?.error,
        details: errorBody?.details,
      },
    );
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

export async function checkApiHealth(): Promise<void> {
  const response = await fetch(`${getApiBaseUrl()}/health`);
  if (!response.ok) {
    throw new Error(`API health check failed with HTTP ${response.status}.`);
  }
}

export function login(body: LoginRequest): Promise<Session> {
  return request<Session>("/auth/login", { method: "POST", body });
}

export function register(body: RegisterRequest): Promise<User> {
  return request<User>("/auth/register", { method: "POST", body });
}

export function logout(token: string): Promise<void> {
  return request<void>("/auth/logout", { method: "POST", token });
}
