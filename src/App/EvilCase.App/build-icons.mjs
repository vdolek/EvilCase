// Generates wwwroot/icons: the PNGs of wwwroot/favicon.svg (purpose any), and its full-bleed variants without the
// rounded corners: apple-touch-icon at the favicon's glyph scale; maskable 192, 256, 333 with the gradient and
// maskable 512 with a flat tile in the manifest's background_color, the glyph at the smaller scale that fits the
// maskable safe zone.
//
// The look and the decisions: docs/app-icons.md.
//
// Usage: node build-icons.mjs        (after `pnpm install`; no parameters, any working directory)
// Replaces the PNGs of wwwroot/icons; the folder is gitignored.
// Exits 1 when @resvg/resvg-js is not installed, favicon.svg or manifest.webmanifest is unreadable, favicon.svg lacks
// the rounded tile with its gradient fill or the glyph group scale(15.4), the manifest lacks background_color, or rendering fails.

import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = dirname(fileURLToPath(import.meta.url));
const wwwroot = join(root, 'wwwroot');
const out = join(wwwroot, 'icons');

function fail(message) {
    console.error(`build-icons: ${message}`);
    process.exit(1);
}

if (!existsSync(join(root, 'node_modules', '@resvg', 'resvg-js'))) {
    fail('@resvg/resvg-js is not installed; run pnpm install first.');
}

let rounded;
let splash;
try {
    rounded = readFileSync(join(wwwroot, 'favicon.svg'), 'utf8');
    splash = JSON.parse(readFileSync(join(wwwroot, 'manifest.webmanifest'), 'utf8')).background_color;
} catch (error) {
    fail(error.message);
}
if (!splash) {
    fail('manifest.webmanifest has no background_color');
}

const fullBleed = rounded.replace(/ rx="[^"]*"/, '');
if (fullBleed === rounded) {
    fail('favicon.svg has no rounded tile (rx="...")');
}
const maskable = fullBleed.replace('scale(15.4)', 'scale(12.6)');
if (maskable === fullBleed) {
    fail('favicon.svg has no glyph group with scale(15.4)');
}
// The 512 px maskable icon is the splash icon, drawn on the manifest's background_color; its tile is flat.
const flat = maskable.replace('fill="url(#tile)"', `fill="${splash}"`);
if (flat === maskable) {
    fail('favicon.svg has no tile fill="url(#tile)"');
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

try {
    const { Resvg } = await import('@resvg/resvg-js');
    mkdirSync(out, { recursive: true });
    for (const { source, size, file } of icons) {
        writeFileSync(join(out, file), new Resvg(source, { fitTo: { mode: 'width', value: size } }).render().asPng());
    }
} catch (error) {
    fail(error.message);
}
console.log(`build-icons: ${icons.length} icons in wwwroot/icons`);
