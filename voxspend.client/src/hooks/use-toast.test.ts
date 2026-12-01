import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TOAST_DEFAULT_DURATION, TOAST_EXIT_MS, TOAST_LIMIT, useToastStore } from "./use-toast";

const add = (title: string, extra = {}) => useToastStore.getState().addToast({ title, ...extra });
const titles = () => useToastStore.getState().toasts.map((t) => t.title);
const openTitles = () => useToastStore.getState().toasts.filter((t) => t.open).map((t) => t.title);

describe("toast store", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    useToastStore.setState({ toasts: [] });
  });
  afterEach(() => vi.useRealTimers());

  it("uses the default duration unless the caller gives one", () => {
    add("a");
    add("b", { duration: 6000 });
    const [a, b] = useToastStore.getState().toasts;
    expect(a.duration).toBe(TOAST_DEFAULT_DURATION);
    expect(b.duration).toBe(6000);
  });

  it("does not remove a toast on its own timer (Radix closes it after its duration)", () => {
    add("undo", { duration: 6000 });
    vi.advanceTimersByTime(5900);
    expect(openTitles()).toEqual(["undo"]);
  });

  it("keeps a closed toast for its exit animation, then removes it", () => {
    const id = add("a");
    useToastStore.getState().toasts[0].onOpenChange?.(false);
    expect(useToastStore.getState().toasts.find((t) => t.id === id)?.open).toBe(false);
    vi.advanceTimersByTime(TOAST_EXIT_MS);
    expect(titles()).toEqual([]);
  });

  it("calls the caller's onOpenChange too", () => {
    const onOpenChange = vi.fn();
    add("a", { onOpenChange });
    useToastStore.getState().toasts[0].onOpenChange?.(false);
    expect(onOpenChange).toHaveBeenCalledWith(false);
  });

  it(`shows at most ${TOAST_LIMIT}, closing the oldest`, () => {
    for (let i = 0; i < TOAST_LIMIT + 1; i++) add(`t${i}`);
    expect(openTitles()).toEqual(["t1", "t2", "t3"].slice(0, TOAST_LIMIT));
    vi.advanceTimersByTime(TOAST_EXIT_MS);
    expect(titles()).toHaveLength(TOAST_LIMIT);
  });

  it("dismisses one toast or all of them", () => {
    const a = add("a");
    add("b");
    useToastStore.getState().dismissToast(a);
    expect(openTitles()).toEqual(["b"]);
    useToastStore.getState().dismissToast();
    expect(openTitles()).toEqual([]);
    vi.advanceTimersByTime(TOAST_EXIT_MS);
    expect(titles()).toEqual([]);
  });
});
