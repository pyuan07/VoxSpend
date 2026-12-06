import { describe, expect, it } from "vitest";
import { buttonVariants } from "./button-variants";

describe("buttonVariants", () => {
  it("uses the default variant and size", () => {
    const classes = buttonVariants();
    expect(classes).toContain("bg-primary");
    expect(classes).toContain("h-9 px-4 py-2");
  });

  it("applies the chosen variant and size", () => {
    const classes = buttonVariants({ variant: "outline", size: "icon" });
    expect(classes).toContain("border-input");
    expect(classes).toContain("h-9 w-9");
    expect(classes).not.toContain("bg-primary ");
  });

  it("appends extra classes", () => {
    expect(buttonVariants({ variant: "ghost", className: "w-full" })).toMatch(/hover:bg-accent.* w-full$/);
  });
});
