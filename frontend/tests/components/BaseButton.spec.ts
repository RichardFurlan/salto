import { mount } from "@vue/test-utils";
import { describe, expect, it } from "vitest";
import BaseButton from "~/components/atoms/BaseButton.vue";

describe("BaseButton", () => {
  it("TI-03: renders disabled button with aria-busy and spinner when loading", async () => {
    const wrapper = mount(BaseButton, {
      props: {
        type: "submit",
        loading: true,
        block: true
      },
      slots: {
        default: "Entrando..."
      }
    });
    const button = wrapper.get("button");
    expect(button.attributes("type")).toBe("submit");
    expect(button.attributes("disabled")).toBeDefined();
    expect(button.attributes("aria-busy")).toBe("true");
    expect(button.classes()).toContain("btn--block");
    expect(button.classes()).toContain("btn--loading");
    expect(wrapper.find(".btn__spinner").exists()).toBe(true);
    expect(button.text()).toContain("Entrando...");
    await button.trigger("click");
    expect(wrapper.emitted("click")).toBeUndefined();
  });

  it("TI-03b: enables button and hides spinner when not loading", () => {
    const wrapper = mount(BaseButton, {
      props: {
        variant: "ghost"
      },
      slots: {
        default: "Sair"
      }
    });
    const button = wrapper.get("button");
    expect(button.attributes("type")).toBe("button");
    expect(button.attributes("disabled")).toBeUndefined();
    expect(button.attributes("aria-busy")).toBeUndefined();
    expect(button.classes()).toContain("btn--ghost");
    expect(wrapper.find(".btn__spinner").exists()).toBe(false);
    expect(button.text()).toBe("Sair");
  });
});
