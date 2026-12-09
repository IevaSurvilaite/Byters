import { getApiBaseUrl } from "./client";

export interface AuthenticatedUser {
  id: number;
  email: string;
  displayName: string;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: "Bearer";
  expiresAt: string;
  user: AuthenticatedUser;
}

interface LoginApiResponse {
  access_token: string;
  token_type: "Bearer";
  expires_at: string;
  user: {
    id: number;
    email: string;
    display_name: string;
  };
}

export interface RegistrationResponse {
  message: string;
}

interface ApiErrorResponse {
  error?: string;
  message?: string;
  details?: Record<string, string>;
}

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly errorCode: string,
    public readonly details?: Record<string, string>,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export function isValidEmailAddress(email: string): boolean {
  if (!email || email.length > 254 || /\s/.test(email)) {
    return false;
  }

  const atIndex = email.indexOf("@");
  if (atIndex <= 0 || atIndex !== email.lastIndexOf("@")) {
    return false;
  }

  const domainParts = email.slice(atIndex + 1).split(".");
  return domainParts.length >= 2 && domainParts.every((part) => part.length > 0);
}

async function request<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const response = await fetch(`${getApiBaseUrl()}/api/v1/auth${path}`, {
    ...init,
    headers: {
      ...(init.body ? { "Content-Type": "application/json" } : {}),
      ...init.headers,
    },
  });

  if (!response.ok) {
    const body = await response.text();
    let apiError: ApiErrorResponse | undefined;
    if (body) {
      try {
        apiError = JSON.parse(body) as ApiErrorResponse;
      } catch (error) {
        if (!(error instanceof SyntaxError)) {
          throw error;
        }
      }
    }
    throw new ApiError(
      apiError?.message ?? `Request failed with HTTP ${response.status}.`,
      response.status,
      apiError?.error ?? "UNKNOWN_ERROR",
      apiError?.details,
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

export function register(
  email: string,
  displayName: string,
  password: string,
): Promise<RegistrationResponse> {
  return request("/register", {
    method: "POST",
    body: JSON.stringify({ email, display_name: displayName, password }),
  });
}

export async function login(email: string, password: string): Promise<LoginResponse> {
  const response = await request<LoginApiResponse>("/login", {
    method: "POST",
    body: JSON.stringify({ email, password }),
  });
  return toLoginResponse(response);
}

function toLoginResponse(response: LoginApiResponse): LoginResponse {
  return {
    accessToken: response.access_token,
    tokenType: response.token_type,
    expiresAt: response.expires_at,
    user: {
      id: response.user.id,
      email: response.user.email,
      displayName: response.user.display_name,
    },
  };
}

export function resendVerificationEmail(email: string): Promise<RegistrationResponse> {
  return request("/resend-verification", {
    method: "POST",
    body: JSON.stringify({ email }),
  });
}

export async function verifyEmail(token: string): Promise<LoginResponse> {
  const response = await request<LoginApiResponse>(
    `/verify-email?token=${encodeURIComponent(token)}`,
  );
  return toLoginResponse(response);
}

export function logout(accessToken: string): Promise<void> {
  return request("/logout", {
    method: "POST",
    headers: { Authorization: `Bearer ${accessToken}` },
  });
}
