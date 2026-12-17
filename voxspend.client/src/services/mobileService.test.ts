import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const backButton: { handler?: (event: { canGoBack: boolean }) => void } = {};

vi.mock("@capacitor/core", () => ({
  Capacitor: { isNativePlatform: () => true, getPlatform: () => "android" },
}));
vi.mock("@capacitor/status-bar", () => ({
  Style: { Dark: "DARK", Light: "LIGHT", Default: "DEFAULT" },
  StatusBar: { setStyle: vi.fn(), setBackgroundColor: vi.fn(), show: vi.fn() },
}));
vi.mock("@capacitor/splash-screen", () => ({ SplashScreen: { hide: vi.fn() } }));
vi.mock("@capacitor/app", () => ({
  App: {
    exitApp: vi.fn(),
    addListener: vi.fn((_event: string, handler: (event: { canGoBack: boolean }) => void) => {
      backButton.handler = handler;
    }),
  },
}));
vi.mock("@capacitor/haptics", () => ({ Haptics: { impact: vi.fn() }, ImpactStyle: {} }));
vi.mock("@capacitor/keyboard", () => ({ Keyboard: { hide: vi.fn() } }));
vi.mock("@/lib/i18n", () => ({ default: { t: (key: string) => `t:${key}` } }));

import { StatusBar } from "@capacitor/status-bar";
import { App } from "@capacitor/app";
import { MobileService } from "./mobileService";

describe("MobileService on Android", () => {
  beforeEach(async () => {
    document.documentElement.classList.add("dark");
    await MobileService.getInstance().initialize();
  });

  afterEach(() => {
    document.documentElement.classList.remove("dark");
    vi.restoreAllMocks();
    window.history.replaceState(null, "", "/");
  });

  it("styles the status bar for the theme already applied", () => {
    expect(StatusBar.setStyle).toHaveBeenLastCalledWith({ style: "DARK" });
    expect(StatusBar.setBackgroundColor).toHaveBeenLastCalledWith({ color: "#1f2937" });
  });

  it("asks in the user's language before exiting from a main page", () => {
    window.history.replaceState(null, "", "/dashboard");
    const confirmSpy = vi.spyOn(window, "confirm").mockReturnValue(true);

    backButton.handler?.({ canGoBack: false });

    expect(confirmSpy).toHaveBeenCalledWith("t:mobile.confirmExit");
    expect(App.exitApp).toHaveBeenCalled();
  });

  it("goes to the dashboard through the router when there is no history", () => {
    window.history.replaceState(null, "", "/reports");
    const popstate = vi.fn();
    window.addEventListener("popstate", popstate);

    backButton.handler?.({ canGoBack: false });

    expect(window.location.pathname).toBe("/dashboard");
    expect(popstate).toHaveBeenCalled();
    window.removeEventListener("popstate", popstate);
  });
});
