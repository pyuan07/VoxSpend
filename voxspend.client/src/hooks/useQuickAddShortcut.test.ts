import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { cleanup, renderHook } from "@testing-library/react";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { useQuickAddShortcut } from "./useQuickAddShortcut";

const press = (key: string, init: KeyboardEventInit = {}, target: EventTarget = window) =>
  target.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true, cancelable: true, ...init }));

describe("N to record", () => {
  afterEach(cleanup);
  beforeEach(() => {
    useQuickAddStore.setState({ isOpen: false });
    document.body.innerHTML = "";
  });

  it("opens the add sheet", () => {
    renderHook(() => useQuickAddShortcut());
    press("n");
    expect(useQuickAddStore.getState().isOpen).toBe(true);
  });

  it("works with caps lock (N)", () => {
    renderHook(() => useQuickAddShortcut());
    press("N");
    expect(useQuickAddStore.getState().isOpen).toBe(true);
  });

  it.each([{ ctrlKey: true }, { metaKey: true }, { altKey: true }, { shiftKey: true }, { repeat: true }])(
    "leaves browser shortcuts alone (%o)",
    (modifiers) => {
      renderHook(() => useQuickAddShortcut());
      press("n", modifiers);
      expect(useQuickAddStore.getState().isOpen).toBe(false);
    }
  );

  it("does nothing while typing", () => {
    renderHook(() => useQuickAddShortcut());
    const input = document.createElement("input");
    document.body.appendChild(input);
    press("n", {}, input);
    expect(useQuickAddStore.getState().isOpen).toBe(false);
  });

  it("does nothing while a dialog is open", () => {
    renderHook(() => useQuickAddShortcut());
    document.body.innerHTML = '<div role="dialog" data-state="open"></div>';
    press("n");
    expect(useQuickAddStore.getState().isOpen).toBe(false);
  });

  it("stops listening when the layout unmounts", () => {
    const { unmount } = renderHook(() => useQuickAddShortcut());
    unmount();
    press("n");
    expect(useQuickAddStore.getState().isOpen).toBe(false);
  });
});
