# Ikony aplikace

## Zdroj

`src/App/EvilCase.App/wwwroot/favicon.svg` je logo a jediný zdroj. Favicon, logo v aplikaci a všechny ikony PWA
a Apple vycházejí z něj; vykresluje je při sestavení `src/App/EvilCase.App/build-icons.mjs`. Značka v aplikaci kreslí
`AppIcons.Scale` na téže dlaždici přes tokeny `--ec-brand-mark-*`.

## Vzhled

- Dlaždice 512 × 512 s diagonálním přechodem od `#4470f2` (vlevo nahoře) k `#1d37a3` (vpravo dole).
- Maskovatelná ikona 512 px a `background_color` manifestu jsou `#3053ca`.
- Bílý obrázek se zaoblenými konci a spoji: váhy `AppIcons.Scale`, tah 2 na mřížce 24 jednotek.
- Poloměr rohů 113 (22 %) v logu a faviconu. Ikony Apple a maskovatelné ikony jdou do kraje; zaoblí je platforma.
- Rámeček obrázku vyplňuje asi 72 % dlaždice v logu, faviconu, ikonách Apple a ikonách pro libovolný účel a asi 60 %
  v maskovatelných ikonách.

## Rozhodnutí

- **Menší obrázek v maskovatelných ikonách.** Launcher Androidu ořízne maskovatelnou ikonu do svého tvaru a nechá jen
  kruh o průměru 80 %; větší obrázek by se uřízl.
- **Plochá maskovatelná ikona 512 px.** Android kreslí úvodní obrazovku PWA z maskovatelné ikony bez masky, na
  `background_color`. Chrome vybírá ikonu úvodní obrazovky podle ideální velikosti 128 dp a ikonu launcheru podle
  83 dp a bere nejmenší ikonu, která je aspoň tak velká. Maskovatelné ikony do 333 px proto drží přechod pro launcher
  a ikona 512 px je plochá v `background_color`, takže úvodní obrazovka ukáže obrázek bez čtverce. Pod hustotou
  pixelů asi 2,6× dostane úvodní obrazovka ikonu s přechodem a její hrana čtverce je slabě vidět.
