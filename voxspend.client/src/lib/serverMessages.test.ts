import { readdirSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { afterEach, describe, expect, it } from "vitest";
import i18n from "./i18n";
import { serverMessages, translateServerMessage } from "./serverMessages";

const rows = Object.values(serverMessages);

/** All C# source the API's messages can come from. */
const backendSource = ["VoxSpend.Core", "VoxSpend.WebApi"]
  .flatMap((project) => {
    const root = resolve(process.cwd(), "..", project);
    return readdirSync(root, { recursive: true, encoding: "utf8" })
      .filter((file) => file.endsWith(".cs") && !/^(bin|obj)[\\/]/.test(file))
      .map((file) => readFileSync(resolve(root, file), "utf8"));
  })
  .join("\n");

const escape = (text: string) => text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}/g))].sort((a, b) => a.localeCompare(b));

describe("serverMessages", () => {
  afterEach(() => i18n.changeLanguage("en"));

  it.each(rows.map((row) => [row[0]]))("matches the backend's text: %s", (en) => {
    // {{name}} is {anything} in an interpolated C# string
    const literal = en.split(/\{\{\w+\}\}/).map(escape).join(String.raw`\{[^}]+\}`);
    expect(backendSource).toMatch(new RegExp(`"${literal}"`));
  });

  it("keeps every value in the translations, except internal ids and type names", () => {
    for (const [en, zhCN, zhTW] of rows) {
      const shown = placeholders(en).filter((name) => name !== "{{id}}" && name !== "{{type}}");
      expect(placeholders(zhCN)).toEqual(shown);
      expect(placeholders(zhTW)).toEqual(shown);
    }
  });

  it("translates a message and keeps its values", async () => {
    await i18n.changeLanguage("zh-CN");
    expect(translateServerMessage("Insufficient balance in Maybank (Savings)")).toBe("Maybank (Savings) 的余额不足。");
    await i18n.changeLanguage("zh-TW");
    expect(translateServerMessage("Tag with name '旅行' already exists")).toBe("已經有一個叫「旅行」的標籤。");
  });

  it("translates each item of a list once", async () => {
    await i18n.changeLanguage("zh-CN");
    expect(
      translateServerMessage(
        "Password does not meet requirements: Password must be at least 8 characters long, Password must contain at least one number"
      )
    ).toBe("密码不符合要求：至少 8 个字符、要有数字");
    expect(
      translateServerMessage(
        "Validation errors during batch creation: Category with ID 4 does not exist, Category with ID 9 does not exist"
      )
    ).toBe("没有保存成功：这个分类已不存在，请重新选择。");
  });

  it("translates the reason inside a message, whole", async () => {
    await i18n.changeLanguage("zh-CN");
    expect(translateServerMessage("Failed to delete account: Insufficient balance in Cash, USD")).toBe(
      "没能删除账户：Cash, USD 的余额不足。"
    );
    expect(translateServerMessage("Failed to delete account")).toBe("没能删除账户，请重试。");
  });

  it("doesn't show the type and id of a missing record", async () => {
    await i18n.changeLanguage("zh-TW");
    expect(translateServerMessage("Entity of type Transaction with id 5 was not found.")).toBe(
      "找不到這筆紀錄，可能已被刪除。"
    );
  });

  it("keeps unknown messages, and everything in English", async () => {
    expect(translateServerMessage("Tag not found")).toBe("Tag not found");
    await i18n.changeLanguage("zh-CN");
    expect(translateServerMessage("Something new")).toBe("Something new");
    expect(translateServerMessage("No speech detected in the audio.")).toBe("No speech detected in the audio.");
  });
});
