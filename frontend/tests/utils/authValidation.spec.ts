import { describe, expect, it } from "vitest";
import {
  normalizeUsername,
  validateAuthForm,
  validatePassword,
  validateUsername
} from "~/utils/authValidation";

describe("authValidation", () => {
  it("TU-01: normalizeUsername trims whitespace and lowercases", () => {
    expect(normalizeUsername("  Ana.Silva  ")).toBe("ana.silva");
    expect(normalizeUsername("\tUSER_01\n")).toBe("user_01");
    expect(normalizeUsername("   ")).toBe("");
  });

  it("TU-02: validateUsername in login mode rejects empty and accepts non-empty strings", () => {
    expect(validateUsername("", "login")).toBe("Informe seu nome de usuário.");
    expect(validateUsername("   ", "login")).toBe("Informe seu nome de usuário.");
    expect(validateUsername("ab", "login")).toBeUndefined();
    expect(validateUsername("usuario@qualquer", "login")).toBeUndefined();
  });

  it("TU-03: validateUsername in register mode enforces length and allowed characters", () => {
    expect(validateUsername("  ", "register")).toBe("Informe seu nome de usuário.");
    expect(validateUsername("ab", "register")).toBe("O usuário deve ter entre 3 e 32 caracteres.");
    expect(validateUsername("a".repeat(33), "register")).toBe("O usuário deve ter entre 3 e 32 caracteres.");
    expect(validateUsername("ana silva", "register")).toBe("Use apenas letras, números, ponto, hífen ou underscore.");
    expect(validateUsername("ana@silva", "register")).toBe("Use apenas letras, números, ponto, hífen ou underscore.");
    expect(validateUsername("ana!silva", "register")).toBe("Use apenas letras, números, ponto, hífen ou underscore.");
    expect(validateUsername("ana.silva_1-2", "register")).toBeUndefined();
    expect(validateUsername("  Ana_01  ", "register")).toBeUndefined();
    expect(validateUsername("a".repeat(3), "register")).toBeUndefined();
    expect(validateUsername("a".repeat(32), "register")).toBeUndefined();
  });

  it("TU-04: validatePassword enforces required in login and complexity in register", () => {
    expect(validatePassword("", "login")).toBe("Informe sua senha.");
    expect(validatePassword("   ", "login")).toBe("Informe sua senha.");
    expect(validatePassword("1", "login")).toBeUndefined();
    expect(validatePassword("", "register")).toBe("Informe sua senha.");
    expect(validatePassword("   ", "register")).toBe("Informe sua senha.");
    expect(validatePassword("12345", "register")).toBe("A senha deve ter no mínimo 6 caracteres.");
    expect(validatePassword("abcdef", "register")).toBe("A senha deve conter letras e números.");
    expect(validatePassword("123456", "register")).toBe("A senha deve conter letras e números.");
    expect(validatePassword("abc123", "register")).toBeUndefined();
    expect(validatePassword("ç12345", "register")).toBeUndefined();
  });

  it("validateAuthForm aggregates field errors for login and register", () => {
    expect(validateAuthForm({ username: "", password: "" }, "login")).toEqual({
      username: "Informe seu nome de usuário.",
      password: "Informe sua senha."
    });
    expect(validateAuthForm({ username: "ab", password: "abcdef" }, "register")).toEqual({
      username: "O usuário deve ter entre 3 e 32 caracteres.",
      password: "A senha deve conter letras e números."
    });
    expect(validateAuthForm({ username: "ana.silva", password: "Password1" }, "register")).toEqual({});
  });
});
