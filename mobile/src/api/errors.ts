import { text } from "../translations";
import { ApiError } from "./apiError";

function messageByStatus(status: number | undefined): string {
  switch (status) {
    case 400:
      return text.errors.byCode.VALIDATION_ERROR;
    case 401:
      return text.errors.byCode.UNAUTHORIZED;
    case 403:
      return text.errors.byCode.FORBIDDEN;
    case 404:
      return text.errors.notFoundOrUnsupported;
    case 413:
      return text.errors.byCode.FILE_TOO_LARGE;
    case 415:
      return text.errors.byCode.UNSUPPORTED_FILE_TYPE;
    case 429:
      return text.errors.tooManyRequests;
    default:
      return text.errors.server;
  }
}

export function getErrorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return text.errors.unexpected;
  }
  if (error.kind === "network") {
    return text.errors.network;
  }
  if (error.kind === "timeout") {
    return text.errors.timeout;
  }
  return error.code ? text.errors.byCode[error.code] : messageByStatus(error.status);
}

export function getFieldErrors(error: unknown): Record<string, string> {
  return error instanceof ApiError && error.details ? error.details : {};
}
