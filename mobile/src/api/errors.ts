import { ApiError } from "./apiError";
import type { ErrorCode } from "./types";

const messagesByCode: Record<ErrorCode, string> = {
  VALIDATION_ERROR: "Patikrink įvestus duomenis.",
  EMAIL_TAKEN: "Šis el. pašto adresas jau užregistruotas.",
  INVALID_CREDENTIALS: "Neteisingas el. pašto adresas arba slaptažodis.",
  SESSION_EXPIRED: "Sesija baigėsi. Prisijunk iš naujo.",
  UNAUTHORIZED: "Reikia prisijungti iš naujo.",
  FORBIDDEN: "Neturi teisės atlikti šio veiksmo.",
  NOT_FOUND: "Nerasta.",
  CHANNEL_NAME_TAKEN: "Kanalo pavadinimas jau užimtas.",
  NOT_A_MEMBER: "Nesi šio kanalo narys.",
  OWNER_MUST_TRANSFER: "Pirma perduok kanalo savininko teises kitam nariui.",
  MESSAGE_DELETED: "Ištrintos žinutės redaguoti negalima.",
  FILE_TOO_LARGE: "Failas per didelis. Didžiausias leistinas dydis yra 10 MB.",
  UNSUPPORTED_FILE_TYPE: "Šio tipo failų siųsti negalima.",
};

function messageByStatus(status: number | undefined): string {
  switch (status) {
    case 400:
      return messagesByCode.VALIDATION_ERROR;
    case 401:
      return messagesByCode.UNAUTHORIZED;
    case 403:
      return messagesByCode.FORBIDDEN;
    case 404:
      return "Serveris šios funkcijos dar nepalaiko arba įrašas nerastas.";
    case 413:
      return messagesByCode.FILE_TOO_LARGE;
    case 415:
      return messagesByCode.UNSUPPORTED_FILE_TYPE;
    case 429:
      return "Per daug bandymų. Palauk ir bandyk vėl.";
    default:
      return "Serverio klaida. Bandyk dar kartą vėliau.";
  }
}

export function getErrorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return "Įvyko netikėta klaida. Bandyk dar kartą.";
  }

  if (error.kind === "network") {
    return "Nepavyko pasiekti serverio. Patikrink interneto ryšį.";
  }

  if (error.kind === "timeout") {
    return "Serveris neatsako. Bandyk dar kartą.";
  }

  if (error.code) {
    return messagesByCode[error.code] ?? messageByStatus(error.status);
  }

  return messageByStatus(error.status);
}

export function getFieldErrors(error: unknown): Record<string, string> {
  if (error instanceof ApiError && error.details) {
    return error.details;
  }
  return {};
}
