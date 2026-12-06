import { afterEach, describe, expect, it, vi } from "vitest";
import { cleanup, renderHook } from "@testing-library/react";
import { GO_TO_WINDOW_MS, resolveShortcut, useKeyboardShortcuts } from "./useKeyboardShortcuts";

const press = (key: string, init: KeyboardEventInit = {}, target: EventTarget = window) =>
  target.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true, cancelable: true, ...init }));

describe("resolveShortcut", () => {
  it("? is help; g then a letter goes to a page within the time window", () => {
    expect(resolveShortcut("?", null, 0)).toEqual({ kind: "help" });
    expect(resolveShortcut("t", { key: "g", at: 0 }, 500)).toEqual({ kind: "goto", path: "/transactions" });
    expect(resolveShortcut("t", { key: "g", at: 0 }, GO_TO_WINDOW_MS + 1)).toBeNull();
    expect(resolveShortcut("t", null, 0)).toBeNull();
    expect(resolveShortcut("z", { key: "g", at: 0 }, 10)).toBeNull();
  });
});

describe("useKeyboardShortcuts", () => {
  afterEach(() => {
    cleanup();
    document.body.innerHTML = "";
  });

  it("navigates and shows help", () => {
    const navigate = vi.fn();
    const showHelp = vi.fn();
    renderHook(() => useKeyboardShortcuts({ navigate, showHelp }));
    press("g");
    press("b");
    expect(navigate).toHaveBeenCalledWith("/budgets");
    press("?");
    expect(showHelp).toHaveBeenCalled();
  });

  it("ignores typing, modifiers and open dialogs", () => {
    const navigate = vi.fn();
    renderHook(() => useKeyboardShortcuts({ navigate, showHelp: vi.fn() }));
    const input = document.createElement("input");
    document.body.appendChild(input);
    press("g", {}, input);
    press("d", {}, input);
    press("g", { ctrlKey: true });
    const dialog = document.createElement("div");
    dialog.setAttribute("role", "dialog");
    dialog.dataset.state = "open";
    document.body.appendChild(dialog);
    press("g");
    press("d");
    expect(navigate).not.toHaveBeenCalled();
  });
});
