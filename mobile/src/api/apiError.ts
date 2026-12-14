import type { ErrorCode } from "./types";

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
