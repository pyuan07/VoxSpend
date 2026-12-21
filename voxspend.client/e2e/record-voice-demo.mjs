/**
 * Records the README's voice demo (docs/images/voice-demo.gif): sign in, tap Record, say a sentence,
 * review the two drafts, save.
 *
 * The UI, the API and the database are real. Only the answer of POST /api/voice/voice-to-transaction
 * (speech-to-text + LLM, which need paid keys) is a fixed reply, like the e2e suite's mocked AI step.
 * The microphone is fed a synthesized sentence, so the recording meter moves. Frames come from Chrome's
 * screencast (no Playwright video, which needs its own ffmpeg build).
 *
 * Needs, as for the e2e suite (docs/TESTING.md): the API on http://localhost:5298 in Development (it seeds
 * the demo account) and `npm run build && npm run preview -- --port 5173` with
 * VITE_API_BASE_URL=http://localhost:5173/api. Also ffmpeg and espeak-ng (in /usr/bin, or set FFMPEG_PATH /
 * ESPEAK_PATH). Then, in voxspend.client:
 *   node e2e/record-voice-demo.mjs
 * Optional: CHROMIUM_PATH (a Chrome binary other than Playwright's), DEMO_BASE_URL, DEMO_WORK_DIR, DEMO_KEEP_WORK=1.
 */
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { chromium } from "@playwright/test";

const here = path.dirname(fileURLToPath(import.meta.url));
const output = path.resolve(here, "../../docs/images/voice-demo.gif");
const baseURL = process.env.DEMO_BASE_URL ?? "http://localhost:5173";
const demoUser = { email: "demo@voxspend.com", password: "DemoPassword123!" };
const sentence = "Lunch chicken rice twelve fifty, and Grab home eight.";
const viewport = { width: 390, height: 844 };
// Absolute paths, not a PATH lookup
const ffmpeg = process.env.FFMPEG_PATH ?? "/usr/bin/ffmpeg";
const espeak = process.env.ESPEAK_PATH ?? "/usr/bin/espeak-ng";

const work = fs.mkdtempSync(path.join(process.env.DEMO_WORK_DIR ?? os.tmpdir(), "voxspend-demo-"));
const speech = path.join(work, "speech.wav");
// A pause first, so the meter starts moving after the tap rather than before it
execFileSync(espeak, ["-v", "en-us", "-s", "150", "-g", "4", "-w", path.join(work, "raw.wav"), sentence]);
execFileSync(ffmpeg, ["-y", "-loglevel", "error", "-f", "lavfi", "-t", "0.8", "-i", "anullsrc=r=22050:cl=mono",
  "-i", path.join(work, "raw.wav"), "-filter_complex", "[0:a][1:a]concat=n=2:v=0:a=1", speech]);

const browser = await chromium.launch({
  executablePath: process.env.CHROMIUM_PATH,
  args: [
    "--use-fake-ui-for-media-stream",
    "--use-fake-device-for-media-stream",
    `--use-file-for-fake-audio-capture=${speech}%noloop`,
  ],
});
const context = await browser.newContext({
  baseURL,
  viewport,
  isMobile: true,
  hasTouch: true,
  locale: "en-US",
  timezoneId: "America/New_York", // matches the demo account (USD), so no travel hint
  permissions: ["microphone"],
  serviceWorkers: "block",
});
const page = await context.newPage();

// Never let the UI reach a deployed API (same guard as e2e/fixtures.ts)
const appOrigin = new URL(baseURL).origin;
await page.route(
  (url) => url.pathname.startsWith("/api/") && url.origin !== appOrigin,
  (route) => route.abort()
);

// Show each tap as a ring, so the GIF shows what was pressed
await page.addInitScript(() => {
  window.addEventListener(
    "pointerdown",
    (event) => {
      const ring = document.createElement("div");
      Object.assign(ring.style, {
        position: "fixed", left: `${event.clientX - 22}px`, top: `${event.clientY - 22}px`, width: "44px", height: "44px",
        borderRadius: "50%", background: "rgba(99, 102, 241, 0.35)", border: "2px solid rgba(99, 102, 241, 0.9)",
        pointerEvents: "none", zIndex: "2147483647", transition: "opacity 600ms, transform 600ms",
      });
      document.body.appendChild(ring);
      requestAnimationFrame(() => Object.assign(ring.style, { opacity: "0", transform: "scale(1.6)" }));
      setTimeout(() => ring.remove(), 700);
    },
    true
  );
});

// Ids for the fixed reply come from the demo account itself
const api = context.request;
const login = await (await api.post("/api/auth/login", { data: demoUser })).json();
const headers = { Authorization: `Bearer ${login.data.token}` };
const categories = (await (await api.get("/api/categories", { headers })).json()).data;
const accounts = (await (await api.get("/api/accounts", { headers })).json()).data;
const account = accounts.find((a) => a.isDefault) ?? accounts[0];
const categoryId = (name) => categories.find((c) => c.name === name).id;
// Today in the browser's time zone, not UTC, so evening runs don't date the drafts tomorrow
const today = `${new Intl.DateTimeFormat("en-CA", { timeZone: "America/New_York" }).format(new Date())}T12:00:00Z`;
const draft = (description, amount, category) => ({
  description, amount, currency: account.currency, type: 0, transactionDate: today,
  categoryId: categoryId(category), accountId: account.id, confidence: 0.95, originalVoiceText: sentence,
});

await page.route("**/api/voice/voice-to-transaction**", async (route) => {
  await new Promise((resolve) => setTimeout(resolve, 1800)); // about as long as the real pipeline takes
  await route.fulfill({
    json: {
      success: true,
      data: [draft("Lunch - chicken rice", 12.5, "Food & Dining"), draft("Grab home", 8, "Transportation")],
    },
  });
});

await page.goto("/login");
await page.getByLabel("Email", { exact: true }).fill(demoUser.email);
await page.getByLabel("Password", { exact: true }).fill(demoUser.password);
await page.getByRole("button", { name: "Sign In", exact: true }).click();
await page.waitForURL(/\/dashboard$/);
await page.waitForLoadState("networkidle");
await page.waitForTimeout(1500);

// Chrome's screencast sends a frame whenever the page repaints; each is kept with its time
const frames = [];
const cdp = await context.newCDPSession(page);
cdp.on("Page.screencastFrame", ({ data, metadata, sessionId }) => {
  const file = path.join(work, `frame-${String(frames.length).padStart(5, "0")}.jpg`);
  fs.writeFileSync(file, Buffer.from(data, "base64"));
  frames.push({ file, time: metadata.timestamp });
  void cdp.send("Page.screencastFrameAck", { sessionId }).catch(() => {});
});
await cdp.send("Page.startScreencast", { format: "jpeg", quality: 92, everyNthFrame: 1 });
await page.waitForTimeout(800);

await page.getByTestId("nav-record").click();
const sheet = page.getByRole("dialog", { name: "Add New Transaction" });
await sheet.waitFor();
await page.waitForTimeout(1200);

await sheet.getByRole("button", { name: "Start Voice Input" }).click();
await page.waitForTimeout(5000); // the sentence plays into the fake microphone
await sheet.getByRole("button", { name: "Stop and add" }).click();

const save = sheet.getByRole("button", { name: /^Save \(2\)/ });
await save.waitFor({ timeout: 15_000 });
await page.waitForTimeout(3500);
await save.click();
await sheet.waitFor({ state: "hidden" });
await page.waitForTimeout(3000);

await cdp.send("Page.stopScreencast");
await context.close();
await browser.close();

// Each frame stays on screen until the next one arrived, as it did in the browser
const list = path.join(work, "frames.txt");
const lines = frames.flatMap((frame, i) => {
  const next = frames[i + 1]?.time ?? frame.time + 0.5;
  return [`file '${frame.file}'`, `duration ${Math.max(0.01, next - frame.time).toFixed(3)}`];
});
fs.writeFileSync(list, [...lines, `file '${frames.at(-1).file}'`].join("\n"));
const length = frames.at(-1).time - frames[0].time;

// 12 fps and a palette fitted to the clip keep the GIF small and sharp
const palette = path.join(work, "palette.png");
const filters = "fps=12,scale=390:-1:flags=lanczos";
const input = ["-f", "concat", "-safe", "0", "-i", list];
execFileSync(ffmpeg, ["-y", "-loglevel", "error", ...input, "-vf", `${filters},palettegen=stats_mode=diff`, palette]);
execFileSync(ffmpeg, ["-y", "-loglevel", "error", ...input, "-i", palette,
  "-lavfi", `${filters}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle`, "-loop", "0", output]);

if (!process.env.DEMO_KEEP_WORK) fs.rmSync(work, { recursive: true, force: true });
console.log(`Wrote ${output} (${(fs.statSync(output).size / 1024 / 1024).toFixed(1)} MB, ${length.toFixed(1)} s)`);
