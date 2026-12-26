export type AuthMode = "login" | "register";

export interface AuthFormValues {
  username: string;
  password: string;
}

export interface AuthFieldErrors {
  username?: string;
  password?: string;
}

const USERNAME_PATTERN = /^[a-z0-9._-]+$/;
const LETTER_PATTERN = /[A-Za-zÀ-ÿ]/;
const DIGIT_PATTERN = /\d/;

export function normalizeUsername(value: string): string {
  return value.trim().toLowerCase();
}

export function validateUsername(value: string, mode: AuthMode): string | undefined {
  const normalized = normalizeUsername(value);
  if (normalized.length === 0) {
    return "Informe seu nome de usuário.";
  }
  if (mode === "register") {
    if (normalized.length < 3 || normalized.length > 32) {
      return "O usuário deve ter entre 3 e 32 caracteres.";
    }
    if (!USERNAME_PATTERN.test(normalized)) {
      return "Use apenas letras, números, ponto, hífen ou underscore.";
    }
  }
  return undefined;
}

export function validatePassword(value: string, mode: AuthMode): string | undefined {
  if (value.trim().length === 0) {
    return "Informe sua senha.";
  }
  if (mode === "register") {
    if (value.length < 6) {
      return "A senha deve ter no mínimo 6 caracteres.";
    }
    if (!LETTER_PATTERN.test(value) || !DIGIT_PATTERN.test(value)) {
      return "A senha deve conter letras e números.";
    }
  }
  return undefined;
}

export function validateAuthForm(values: AuthFormValues, mode: AuthMode): AuthFieldErrors {
  const errors: AuthFieldErrors = {};
  const usernameError = validateUsername(values.username, mode);
  if (usernameError) {
    errors.username = usernameError;
  }
  const passwordError = validatePassword(values.password, mode);
  if (passwordError) {
    errors.password = passwordError;
  }
  return errors;
}
