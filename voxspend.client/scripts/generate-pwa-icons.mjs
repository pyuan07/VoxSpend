// Renders the PWA / home-screen PNG icons in public/icons from public/favicon.svg's artwork.
// Run after changing the logo:  node scripts/generate-pwa-icons.mjs
// Needs Playwright's Chromium (npm run test:e2e:install-browser), or set CHROMIUM_PATH to a Chromium binary.
import { readFile, mkdir } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { chromium } from "@playwright/test";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");
const favicon = await readFile(join(root, "public/favicon.svg"), "utf8");
const outDir = join(root, "public/icons");
await mkdir(outDir, { recursive: true });

// The artwork without its rounded tile, so it can sit on a full-bleed background.
const inner = favicon
  .replace(/^[\s\S]*?<\/defs>/, "")
  .replace(/<rect[^>]*\/>/, "")
  .replace(/<\/svg>\s*$/, "");
const gradient = `<defs><linearGradient id="g" x1="0" y1="0" x2="64" y2="64" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#4f46e5"/><stop offset="1" stop-color="#7c3aed"/></linearGradient></defs>`;

/** Full-bleed square; the artwork shrunk to `scale` so platform masks (circle, squircle) don't clip it. */
const fullBleed = (scale) => {
  const offset = (64 - 64 * scale) / 2;
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">${gradient}<rect width="64" height="64" fill="url(#g)"/><g transform="translate(${offset} ${offset}) scale(${scale})">${inner}</g></svg>`;
};

const icons = [
  // "any" icons keep the rounded tile with transparent corners, like the favicon.
  { file: "pwa-192.png", size: 192, svg: favicon },
  { file: "pwa-512.png", size: 512, svg: favicon },
  // Maskable: everything important inside the central 80% safe zone.
  { file: "maskable-512.png", size: 512, svg: fullBleed(0.7) },
  // iOS rounds the corners itself and shows transparency as black, so no transparent corners.
  { file: "apple-touch-icon-180.png", size: 180, svg: fullBleed(0.8) },
];

const browser = await chromium.launch(process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {});
try {
  const page = await browser.newPage({ deviceScaleFactor: 1 });
  for (const { file, size, svg } of icons) {
    await page.setViewportSize({ width: size, height: size });
    const sized = svg.replace("<svg ", `<svg width="${size}" height="${size}" `);
    await page.setContent(`<html><body style="margin:0;background:transparent">${sized}</body></html>`);
    await page.locator("svg").screenshot({ path: join(outDir, file), omitBackground: true });
    console.log(`public/icons/${file}`);
  }
} finally {
  await browser.close();
}
