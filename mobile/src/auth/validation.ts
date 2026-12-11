import { text } from "../translations";

export const PASSWORD_MIN_LENGTH = 8;
export const DISPLAY_NAME_MIN_LENGTH = 2;
export const DISPLAY_NAME_MAX_LENGTH = 50;
const EMAIL_MAX_LENGTH = 254;

function isValidEmailFormat(email: string): boolean {
  const parts = email.split("@");
  if (parts.length !== 2 || /\s/.test(email) || email.length > EMAIL_MAX_LENGTH) {
    return false;
  }

  const [local, domain] = parts;
  const domainParts = domain.split(".");
  return local.length > 0 && domainParts.length >= 2 && domainParts.every(Boolean);
}

export function validateEmail(value: string): string | undefined {
  const email = value.trim();
  if (!email) {
    return text.validation.emailRequired;
  }
  return isValidEmailFormat(email) ? undefined : text.validation.emailInvalid;
}

export function validateDisplayName(value: string): string | undefined {
  const length = value.trim().length;
  if (length < DISPLAY_NAME_MIN_LENGTH) {
    return text.validation.displayNameTooShort(DISPLAY_NAME_MIN_LENGTH);
  }
  if (length > DISPLAY_NAME_MAX_LENGTH) {
    return text.validation.displayNameTooLong(DISPLAY_NAME_MAX_LENGTH);
  }
  return undefined;
}

export function validatePassword(value: string): string | undefined {
  if (!value) {
    return text.validation.passwordRequired;
  }
  if (value.length < PASSWORD_MIN_LENGTH) {
    return text.validation.passwordTooShort(PASSWORD_MIN_LENGTH);
  }
  return undefined;
}

export function validatePasswordConfirmation(
  password: string,
  confirmation: string,
): string | undefined {
  if (!confirmation) {
    return text.validation.passwordRepeatRequired;
  }
  return password === confirmation ? undefined : text.validation.passwordsDoNotMatch;
}

export function validateLoginPassword(value: string): string | undefined {
  return value ? undefined : text.validation.passwordRequired;
}
