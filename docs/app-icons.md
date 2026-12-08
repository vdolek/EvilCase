# App icons

## Source

`src/App/EvilCase.App/wwwroot/favicon.svg` is the logo and the only source. The favicon, the logo in the app and every
PWA and Apple icon come from it; `src/App/EvilCase.App/build-icons.mjs` renders them at build time. The brand mark in
the app draws `AppIcons.Scale` on the same tile through the `--ec-brand-mark-*` tokens.

## Look

- A 512 × 512 tile with a diagonal gradient from `#4470f2` (top left) to `#1d37a3` (bottom right).
- The maskable 512 px icon and the manifest's `background_color` are `#3053ca`.
- A white picture with round caps and joins: the scales of `AppIcons.Scale`, stroke 2 on a 24-unit grid.
- Corner radius 113 (22 %) in the logo and favicon. The Apple and maskable icons are full-bleed; the platform rounds
  them.
- The picture's box fills about 72 % of the tile in the logo, favicon, Apple and any-purpose icons, and about 60 % in
  the maskable icons.

## Decisions

- **Smaller picture in maskable icons.** An Android launcher crops a maskable icon to its own shape and keeps only the
  circle of 80 % diameter; a larger picture gets cut.
- **Flat 512 px maskable icon.** Android draws the PWA splash screen from a maskable icon without the mask, on
  `background_color`. Chrome picks the splash icon by an ideal size of 128 dp and the launcher icon by 83 dp, taking
  the smallest icon at least that large. The maskable icons up to 333 px therefore keep the gradient for the launcher,
  and the 512 px one is flat in `background_color`, so the splash shows the picture without a square. Below about 2.6×
  pixel density the splash gets a gradient icon and its square edge shows faintly.
