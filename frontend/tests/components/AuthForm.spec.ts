import { mount } from "@vue/test-utils";
import { defineComponent, h } from "vue";
import { describe, expect, it } from "vitest";
import BaseButton from "~/components/atoms/BaseButton.vue";
import BaseInput from "~/components/atoms/BaseInput.vue";
import AuthForm from "~/components/molecules/AuthForm.vue";

const NuxtLinkStub = defineComponent({
  name: "NuxtLink",
  props: {
    to: {
      type: String,
      required: true
    }
  },
  setup(props, { slots }) {
    return () => h("a", { href: props.to }, slots.default?.());
  }
});

function mountAuthForm(props: { mode: "login" | "register"; loading?: boolean; serverError?: string }) {
  return mount(AuthForm, {
    props,
    global: {
      components: {
        BaseInput,
        BaseButton,
        NuxtLink: NuxtLinkStub
      }
    }
  });
}

describe("AuthForm", () => {
  it("TI-04: blocks empty login submit with inline errors and emits normalized payload when valid", async () => {
    const wrapper = mountAuthForm({ mode: "login" });
    await wrapper.get("form").trigger("submit");
    expect(wrapper.emitted("submit")).toBeUndefined();
    const errors = wrapper.findAll(".field__error");
    expect(errors).toHaveLength(2);
    expect(errors[0].text()).toBe("Informe seu nome de usuário.");
    expect(errors[1].text()).toBe("Informe sua senha.");
    const [usernameInput, passwordInput] = wrapper.findAll("input");
    expect(usernameInput.attributes("autocomplete")).toBe("username");
    expect(passwordInput.attributes("autocomplete")).toBe("current-password");
    await usernameInput.setValue("  Ana.Silva  ");
    await passwordInput.setValue("segredo1");
    expect(wrapper.findAll(".field__error")).toHaveLength(0);
    await wrapper.get("form").trigger("submit");
    expect(wrapper.emitted("submit")).toEqual([[{ username: "ana.silva", password: "segredo1" }]]);
  });

  it("TI-05: validates register rules, uses new-password autocomplete and emits valid payload", async () => {
    const wrapper = mountAuthForm({ mode: "register" });
    const [usernameInput, passwordInput] = wrapper.findAll("input");
    expect(passwordInput.attributes("autocomplete")).toBe("new-password");
    await usernameInput.setValue("ab");
    await passwordInput.setValue("abcdef");
    await wrapper.get("form").trigger("submit");
    expect(wrapper.emitted("submit")).toBeUndefined();
    expect(wrapper.findAll(".field__error").map((node) => node.text())).toEqual([
      "O usuário deve ter entre 3 e 32 caracteres.",
      "A senha deve conter letras e números."
    ]);
    await passwordInput.setValue("12345");
    await wrapper.get("form").trigger("submit");
    expect(wrapper.emitted("submit")).toBeUndefined();
    expect(wrapper.findAll(".field__error")[1].text()).toBe("A senha deve ter no mínimo 6 caracteres.");
    await usernameInput.setValue("Ana.Silva");
    await passwordInput.setValue("abc123");
    await wrapper.get("form").trigger("submit");
    expect(wrapper.emitted("submit")).toEqual([[{ username: "ana.silva", password: "abc123" }]]);
  });

  it("TI-06: displays serverError alert, disables controls while loading and links between routes", () => {
    const loginWrapper = mountAuthForm({
      mode: "login",
      loading: true,
      serverError: "Credenciais inválidas."
    });
    const alert = loginWrapper.get("[role='alert']");
    expect(alert.text()).toContain("Credenciais inválidas.");
    for (const input of loginWrapper.findAll("input")) {
      expect(input.attributes("disabled")).toBeDefined();
    }
    const submitButton = loginWrapper.get("button[type='submit']");
    expect(submitButton.attributes("disabled")).toBeDefined();
    expect(submitButton.attributes("aria-busy")).toBe("true");
    expect(submitButton.text()).toContain("Entrando...");
    expect(loginWrapper.get("a").attributes("href")).toBe("/register");
    const registerWrapper = mountAuthForm({ mode: "register" });
    expect(registerWrapper.get("a").attributes("href")).toBe("/login");
  });
});
