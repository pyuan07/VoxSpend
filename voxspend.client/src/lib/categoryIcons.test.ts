import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import {
  CATEGORY_ICON_CHOICES,
  categoryIconFor,
  categoryIconMap,
  defaultCategoryIcon,
  iconLabel,
} from "./categoryIcons";

/** Icon names the database seeds for the built-in categories. */
const seededIcons = (): string[] => {
  // Vitest runs from voxspend.client (npm test, CI)
  const path = resolve(process.cwd(), "../VoxSpend.Data/Configurations/CategoryConfiguration.cs");
  return [...readFileSync(path, "utf8").matchAll(/Icon = "([^"]+)"/g)].map((m) => m[1]);
};

describe("category icons", () => {
  it("renders every icon the built-in categories are seeded with", () => {
    const icons = seededIcons();
    expect(icons.length).toBeGreaterThanOrEqual(27);
    expect(icons.filter((name) => !categoryIconFor(name))).toEqual([]);
  });

  it("offers every known icon in the picker, once each", () => {
    expect(CATEGORY_ICON_CHOICES).toEqual(Object.keys(categoryIconMap));
    expect(new Set(CATEGORY_ICON_CHOICES).size).toBe(CATEGORY_ICON_CHOICES.length);
    expect(CATEGORY_ICON_CHOICES.length).toBeGreaterThanOrEqual(40);
  });

  it("stores kebab-case names only", () => {
    expect(CATEGORY_ICON_CHOICES.filter((name) => !/^[a-z0-9]+(-[a-z0-9]+)*$/.test(name))).toEqual([]);
  });

  it("looks names up case-insensitively and returns nothing for unknown ones", () => {
    expect(categoryIconFor("Utensils")).toBe(categoryIconMap.utensils);
    expect(categoryIconFor("restaurant")).toBeUndefined();
    expect(categoryIconFor("")).toBeUndefined();
    expect(categoryIconFor(null)).toBeUndefined();
  });

  it("starts new categories with an icon from the picker", () => {
    expect(CATEGORY_ICON_CHOICES).toContain(defaultCategoryIcon(false));
    expect(CATEGORY_ICON_CHOICES).toContain(defaultCategoryIcon(true));
  });

  it("turns names into readable labels", () => {
    expect(iconLabel("car-front")).toBe("Car front");
    expect(iconLabel("gamepad-2")).toBe("Gamepad");
    expect(iconLabel("coffee")).toBe("Coffee");
  });
});
