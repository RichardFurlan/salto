import { mount } from "@vue/test-utils";
import { describe, expect, it } from "vitest";
import BaseInput from "~/components/atoms/BaseInput.vue";

describe("BaseInput", () => {
  it("TI-01: associates label via for/id, updates v-model and connects error aria attributes", async () => {
    const wrapper = mount(BaseInput, {
      props: {
        id: "username-field",
        label: "Usuário",
        modelValue: "",
        hint: "Dica inicial",
        error: "Informe seu nome de usuário.",
        "onUpdate:modelValue": (value: string) => wrapper.setProps({ modelValue: value })
      }
    });
    const label = wrapper.get("label");
    const input = wrapper.get("input");
    const errorMessage = wrapper.get(".field__error");
    expect(label.attributes("for")).toBe("username-field");
    expect(input.attributes("id")).toBe("username-field");
    expect(input.attributes("aria-invalid")).toBe("true");
    expect(input.attributes("aria-describedby")).toBe("username-field-error");
    expect(errorMessage.attributes("id")).toBe("username-field-error");
    expect(errorMessage.text()).toBe("Informe seu nome de usuário.");
    expect(wrapper.find(".field__hint").exists()).toBe(false);
    await input.setValue("ana.silva");
    expect(wrapper.emitted("update:modelValue")).toEqual([["ana.silva"]]);
    expect(wrapper.props("modelValue")).toBe("ana.silva");
  });

  it("TI-01b: connects hint via aria-describedby when there is no error", () => {
    const wrapper = mount(BaseInput, {
      props: {
        id: "hint-field",
        label: "Usuário",
        hint: "3 a 32 caracteres."
      }
    });
    const input = wrapper.get("input");
    const hint = wrapper.get(".field__hint");
    expect(input.attributes("aria-invalid")).toBeUndefined();
    expect(input.attributes("aria-describedby")).toBe("hint-field-hint");
    expect(hint.attributes("id")).toBe("hint-field-hint");
  });

  it("TI-02: toggles password visibility and updates aria-pressed and aria-label", async () => {
    const wrapper = mount(BaseInput, {
      props: {
        label: "Senha",
        type: "password",
        showPasswordToggle: true
      }
    });
    const input = wrapper.get("input");
    const toggle = wrapper.get("button.field__toggle");
    expect(wrapper.find("label button").exists()).toBe(false);
    expect(input.attributes("type")).toBe("password");
    expect(toggle.attributes("type")).toBe("button");
    expect(toggle.attributes("aria-pressed")).toBe("false");
    expect(toggle.attributes("aria-label")).toBe("Mostrar senha");
    await toggle.trigger("click");
    expect(input.attributes("type")).toBe("text");
    expect(toggle.attributes("aria-pressed")).toBe("true");
    expect(toggle.attributes("aria-label")).toBe("Ocultar senha");
    await toggle.trigger("click");
    expect(input.attributes("type")).toBe("password");
    expect(toggle.attributes("aria-pressed")).toBe("false");
    expect(toggle.attributes("aria-label")).toBe("Mostrar senha");
  });
});
