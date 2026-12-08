// Renders the app icons of the web app manifest and iOS into wwwroot/icons: the PNGs of
// wwwroot/favicon.svg (purpose any), and its full-bleed variants without the rounded corners:
// apple-touch-icon at the favicon's glyph scale; maskable 192, 256, 333 with the gradient and
// maskable 512 with a flat tile, the glyph at the smaller scale that fits the maskable safe zone.
//
// Usage: PLAYWRIGHT_BROWSERS_PATH=/opt/pw-browsers node render.mjs   (no parameters, any working directory)
// PLAYWRIGHT_MODULE names Playwright's index.mjs; the default is the global install under /opt/node22.
// Overwrites the PNGs; exits 1 when Playwright or its Chromium is missing, a source is unreadable
// or favicon.svg lacks the rounded tile, its gradient fill or the glyph group scale(15.4), or the manifest lacks background_color.

import { mkdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const wwwroot = join(here, '..', 'wwwroot');
const out = join(wwwroot, 'icons');
const playwright = process.env.PLAYWRIGHT_MODULE ?? '/opt/node22/lib/node_modules/playwright/index.mjs';

let rounded;
try {
    rounded = readFileSync(join(wwwroot, 'favicon.svg'), 'utf8');
} catch (error) {
    console.error(`render: ${error.message}`);
    process.exit(1);
}
const fullBleed = rounded.replace(/ rx="[^"]*"/, '');
// The 512 px maskable icon is the splash icon, drawn on the manifest's background_color; its tile is flat.
let splash;
try {
    splash = JSON.parse(readFileSync(join(wwwroot, 'manifest.webmanifest'), 'utf8')).background_color;
} catch (error) {
    console.error(`render: ${error.message}`);
    process.exit(1);
}
if (!splash) {
    console.error('render: manifest.webmanifest has no background_color');
    process.exit(1);
}
const maskableScale = 'scale(12.6)';
const maskable = fullBleed.replace('scale(15.4)', maskableScale);
const flat = maskable.replace('fill="url(#tile)"', `fill="${splash}"`);
if (fullBleed === rounded || flat === maskable) {
    console.error('render: favicon.svg has no <rect rx="..." fill="url(#tile)" />');
    process.exit(1);
}
if (maskable === fullBleed) {
    console.error('render: favicon.svg has no glyph group with scale(15.4)');
    process.exit(1);
}
const icons = [
    { source: rounded, size: 192, file: 'icon-192.png' },
    { source: rounded, size: 512, file: 'icon-512.png' },
    { source: fullBleed, size: 180, file: 'apple-touch-icon.png' },
    { source: maskable, size: 192, file: 'icon-maskable-192.png' },
    { source: maskable, size: 256, file: 'icon-maskable-256.png' },
    { source: maskable, size: 333, file: 'icon-maskable-333.png' },
    { source: flat, size: 512, file: 'icon-maskable-512.png' },
];

let chromium;
try {
    ({ chromium } = await import(playwright));
} catch (error) {
    console.error(`render: cannot load Playwright from ${playwright}: ${error.message}`);
    process.exit(1);
}

mkdirSync(out, { recursive: true });
const browser = await chromium.launch().catch(error => {
    console.error(`render: cannot start Chromium: ${error.message}`);
    process.exit(1);
});

try {
    for (const { source, size, file } of icons) {
        const svg = source.replace('<svg ', `<svg width="${size}" height="${size}" `);
        const page = await browser.newPage({ viewport: { width: size, height: size } });
        await page.setContent(`<style>html, body { margin: 0; background: transparent; } svg { display: block; }</style>${svg}`);
        await page.screenshot({ path: join(out, file), omitBackground: true });
        await page.close();
        console.log(`render: ${file}`);
    }
} catch (error) {
    console.error(`render: ${error.message}`);
    process.exitCode = 1;
} finally {
    await browser.close();
}
