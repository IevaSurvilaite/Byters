export const PASSWORD_MIN_LENGTH = 8;
export const DISPLAY_NAME_MIN_LENGTH = 2;
export const DISPLAY_NAME_MAX_LENGTH = 50;
const EMAIL_MAX_LENGTH = 254;

export function validateEmail(value: string): string | undefined {
  const email = value.trim();

  if (!email) {
    return "Įvesk el. pašto adresą.";
  }

  const parts = email.split("@");
  const [local, domain] = parts;
  const domainParts = domain?.split(".") ?? [];

  const isValid =
    email.length <= EMAIL_MAX_LENGTH &&
    !/\s/.test(email) &&
    parts.length === 2 &&
    local.length > 0 &&
    domainParts.length >= 2 &&
    domainParts.every((part) => part.length > 0);

  return isValid
    ? undefined
    : "Neteisingas el. pašto formatas, pvz. vardas@pavyzdys.lt.";
}

export function validateDisplayName(value: string): string | undefined {
  const name = value.trim();

  if (name.length < DISPLAY_NAME_MIN_LENGTH) {
    return `Vardas turi būti bent ${DISPLAY_NAME_MIN_LENGTH} simbolių.`;
  }
  if (name.length > DISPLAY_NAME_MAX_LENGTH) {
    return `Vardas negali būti ilgesnis nei ${DISPLAY_NAME_MAX_LENGTH} simbolių.`;
  }
  return undefined;
}

export function validatePassword(value: string): string | undefined {
  if (!value) {
    return "Įvesk slaptažodį.";
  }
  if (value.length < PASSWORD_MIN_LENGTH) {
    return `Slaptažodis turi būti bent ${PASSWORD_MIN_LENGTH} simbolių.`;
  }
  return undefined;
}

export function validatePasswordConfirmation(
  password: string,
  confirmation: string,
): string | undefined {
  if (!confirmation) {
    return "Pakartok slaptažodį.";
  }
  if (password !== confirmation) {
    return "Slaptažodžiai nesutampa.";
  }
  return undefined;
}
