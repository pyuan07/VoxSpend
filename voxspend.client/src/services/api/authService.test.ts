import { describe, expect, it, vi } from "vitest";

const post = vi.fn();
vi.mock("./apiClient", () => ({ default: { post: (...args: unknown[]) => post(...args) } }));

const { default: authService } = await import("./authService");

describe("authService.changePassword", () => {
  it("posts to the change-password endpoint", async () => {
    post.mockResolvedValueOnce({ data: null });
    const body = { currentPassword: "Old-pass1", newPassword: "New-pass2", confirmPassword: "New-pass2" };
    await authService.changePassword(body);
    expect(post).toHaveBeenCalledWith("/auth/change-password", body);
  });

  it("lets a server error reach the form", async () => {
    post.mockRejectedValueOnce(new Error("Current password is incorrect"));
    await expect(
      authService.changePassword({ currentPassword: "x", newPassword: "New-pass2", confirmPassword: "New-pass2" })
    ).rejects.toThrow("Current password is incorrect");
  });
});
