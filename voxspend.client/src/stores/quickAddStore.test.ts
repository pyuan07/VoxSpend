import { beforeEach, describe, expect, it } from "vitest";
import { useQuickAddStore } from "./quickAddStore";

describe("quick-add store", () => {
  beforeEach(() => useQuickAddStore.setState({ isOpen: false, savedAt: 0, defaultDate: undefined }));

  it("opens for today and closes", () => {
    useQuickAddStore.getState().open();
    expect(useQuickAddStore.getState()).toMatchObject({ isOpen: true, defaultDate: undefined });
    useQuickAddStore.getState().close();
    expect(useQuickAddStore.getState().isOpen).toBe(false);
  });

  it("opens for a picked day, and a plain open clears it again", () => {
    useQuickAddStore.getState().openForDate("2026-11-03");
    expect(useQuickAddStore.getState()).toMatchObject({ isOpen: true, defaultDate: "2026-11-03" });
    useQuickAddStore.getState().open();
    expect(useQuickAddStore.getState().defaultDate).toBeUndefined();
  });

  it("ignores a malformed date", () => {
    useQuickAddStore.getState().openForDate("3 Nov");
    expect(useQuickAddStore.getState()).toMatchObject({ isOpen: true, defaultDate: undefined });
  });

  it("bumps savedAt so pages can refetch", () => {
    useQuickAddStore.getState().markSaved();
    expect(useQuickAddStore.getState().savedAt).toBeGreaterThan(0);
  });
});
