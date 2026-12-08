import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Tag } from "@/types";

const getTags = vi.fn();
const getTagSuggestions = vi.fn();
const createTag = vi.fn();
const updateTag = vi.fn();
const deleteTag = vi.fn();
vi.mock("../services/api/tagService", async (importOriginal) => {
  const actual = (await importOriginal<typeof import("../services/api/tagService")>()).default;
  // Keep the real validation and colour helpers; replace only the HTTP calls
  return {
    default: Object.assign(Object.create(actual), {
      getTags: (...args: unknown[]) => getTags(...args),
      getTagSuggestions: (...args: unknown[]) => getTagSuggestions(...args),
      createTag: (...args: unknown[]) => createTag(...args),
      updateTag: (...args: unknown[]) => updateTag(...args),
      deleteTag: (...args: unknown[]) => deleteTag(...args),
    }),
  };
});

// A tag list saved by an earlier version, before the store is loaded
window.localStorage.setItem("voxspend-tag-store", JSON.stringify({ state: { tags: [{ id: 1, name: "old" }] } }));
const { useTagStore } = await import("./tagStore");

const tag = (id: number, name: string, description?: string): Tag => ({
  id,
  name,
  description,
  color: "#3B82F6",
  createdAt: "2026-01-01T00:00:00Z",
  updatedAt: "2026-01-01T00:00:00Z",
});

const state = () => useTagStore.getState();

describe("tag store", () => {
  beforeEach(() => {
    for (const mock of [getTags, getTagSuggestions, createTag, updateTag, deleteTag]) mock.mockReset();
    useTagStore.setState({ tags: [], suggestions: [], isLoading: false, error: null });
    vi.spyOn(console, "error").mockImplementation(() => {});
  });

  it("removes the tag list earlier versions left in localStorage", () => {
    expect(window.localStorage.getItem("voxspend-tag-store")).toBeNull();
  });

  it("keeps tags out of localStorage", async () => {
    getTags.mockResolvedValue([tag(1, "work")]);
    await state().getTags();
    expect(state().tags).toHaveLength(1);
    expect(window.localStorage.getItem("voxspend-tag-store")).toBeNull();
  });

  it("records the error when tags can't be loaded", async () => {
    getTags.mockRejectedValue(new Error("offline"));
    await state().getTags();
    expect(state().error).toBe("offline");
    expect(state().isLoading).toBe(false);
  });

  it("returns suggestions, or none when the request fails", async () => {
    getTagSuggestions.mockResolvedValueOnce([{ id: 1, name: "work" }]).mockRejectedValueOnce(new Error("offline"));
    await expect(state().getTagSuggestions("wo")).resolves.toEqual([{ id: 1, name: "work" }]);
    await expect(state().getTagSuggestions("wo")).resolves.toEqual([]);
  });

  it("creates a tag with a default colour and reloads the list", async () => {
    createTag.mockResolvedValue({ id: 2, name: "trip" });
    getTags.mockResolvedValue([tag(2, "trip")]);

    await expect(state().createTag({ name: "trip" })).resolves.toEqual({ id: 2, name: "trip" });
    expect(createTag.mock.calls[0][0].color).toMatch(/^#[0-9A-F]{6}$/i);
    expect(state().tags.map((t) => t.name)).toEqual(["trip"]);
  });

  it("rejects an invalid tag without calling the API", async () => {
    await expect(state().createTag({ name: "  " })).rejects.toThrow("Tag name is required");
    await expect(state().updateTag(1, { name: "x".repeat(51), color: "#3B82F6" })).rejects.toThrow("50 characters");
    expect(createTag).not.toHaveBeenCalled();
    expect(updateTag).not.toHaveBeenCalled();
  });

  it("updates a tag and reloads the list", async () => {
    updateTag.mockResolvedValue({ id: 1, name: "home" });
    getTags.mockResolvedValue([tag(1, "home")]);

    await state().updateTag(1, { name: "home", color: "#3B82F6" });
    expect(updateTag).toHaveBeenCalledWith(1, { name: "home", color: "#3B82F6" });
    expect(state().tags[0].name).toBe("home");
  });

  it("removes a deleted tag, and keeps it when the delete fails", async () => {
    useTagStore.setState({ tags: [tag(1, "a"), tag(2, "b")] });
    deleteTag.mockResolvedValueOnce(undefined).mockRejectedValueOnce(new Error("in use"));

    await state().deleteTag(1);
    expect(state().tags.map((t) => t.id)).toEqual([2]);

    await expect(state().deleteTag(2)).rejects.toThrow("in use");
    expect(state().tags.map((t) => t.id)).toEqual([2]);
    expect(state().error).toBe("in use");
  });

  it("finds and searches tags by name or description", () => {
    useTagStore.setState({ tags: [tag(1, "Work"), tag(2, "trip", "Japan holiday")] });
    expect(state().findTagById(2)?.name).toBe("trip");
    expect(state().findTagById(9)).toBeUndefined();
    expect(state().searchTags("WORK").map((t) => t.id)).toEqual([1]);
    expect(state().searchTags("japan").map((t) => t.id)).toEqual([2]);
    expect(state().searchTags("  ")).toHaveLength(2);
  });
});
