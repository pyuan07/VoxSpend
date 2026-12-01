import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { cleanup, renderHook } from "@testing-library/react";
import { useFocusShortcut } from "./useFocusShortcut";

const press = (key: string, init: KeyboardEventInit = {}, target: EventTarget = window) =>
  target.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true, cancelable: true, ...init }));

describe("/ to search", () => {
  let input: HTMLInputElement;
  beforeEach(() => {
    document.body.innerHTML = "";
    input = document.createElement("input");
    document.body.appendChild(input);
  });
  afterEach(cleanup);

  it("focuses the field", () => {
    renderHook(() => useFocusShortcut({ current: input }));
    press("/");
    expect(document.activeElement).toBe(input);
  });

  it("is ignored while typing elsewhere, with modifiers, or with a dialog open", () => {
    const other = document.createElement("textarea");
    document.body.appendChild(other);
    other.focus();
    renderHook(() => useFocusShortcut({ current: input }));
    press("/", {}, other);
    expect(document.activeElement).toBe(other);

    other.blur();
    press("/", { ctrlKey: true });
    expect(document.activeElement).not.toBe(input);

    const dialog = document.createElement("div");
    dialog.setAttribute("role", "dialog");
    dialog.dataset.state = "open";
    document.body.appendChild(dialog);
    press("/");
    expect(document.activeElement).not.toBe(input);
  });

  it("does nothing without a target", () => {
    renderHook(() => useFocusShortcut({ current: null }));
    expect(press("/")).toBe(true); // not prevented
  });
});
