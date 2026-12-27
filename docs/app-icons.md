# Ikony aplikace

Logo je jediný zdroj: při sestavení z něj vzniká favicon, logo v aplikaci i všechny ikony PWA a Apple.

## Vzhled

- Dlaždice 512 × 512 s diagonálním přechodem zleva nahoře doprava dolů.
- Bílá kresba se zaoblenými konci a spoji; barevný detail uvádí *Tato aplikace*.
- Poloměr rohů je 113 (22 %) v logu a faviconu. Ikony Apple a maskovatelné ikony sahají až do kraje;
  zaobluje je platforma.
- Kresba zabírá asi 72 % dlaždice v logu, faviconu, ikonách Apple a ikonách s účelem `any`, asi 60 %
  v maskovatelných ikonách.
- Maskovatelná ikona 512 px je jednobarevná, stejná jako `background_color` manifestu.

## Rozhodnutí

- **Menší kresba v maskovatelných ikonách.** Launcher Androidu ořízne maskovatelnou ikonu do vlastního
  tvaru a nechá jen kruh o průměru 80 %; větší kresba by se ořízla.
- **Jednobarevná maskovatelná ikona 512 px.** Android kreslí úvodní obrazovku PWA z maskovatelné ikony
  bez masky, na `background_color`. Chrome vybírá ikonu úvodní obrazovky podle ideální velikosti
  128 dp a ikonu launcheru podle 83 dp a bere nejmenší ikonu, která je aspoň tak velká. Maskovatelné
  ikony do 333 px si proto nechávají přechod pro launcher a ta s 512 px je jednobarevná, takže úvodní
  obrazovka ukáže kresbu bez čtverce. Při hustotě pixelů pod asi 2,6× dostane úvodní obrazovka ikonu
  s přechodem a okraj čtverce je slabě vidět.

## Tato aplikace

- Zdroj je `src/App/EvilCase.App/wwwroot/favicon.svg`; ikony vykresluje
  `src/App/EvilCase.App/build-icons.mjs`. Logo v aplikaci kreslí `AppIcons.Scale` na téže dlaždici přes
  tokeny `--ec-brand-mark-*`.
- Kresba jsou váhy `AppIcons.Scale`, tah 2 na mřížce 24 jednotek.
- Přechod vede z `#4470f2` do `#1d37a3`; maskovatelná ikona 512 px a `background_color` mají `#3053ca`.
