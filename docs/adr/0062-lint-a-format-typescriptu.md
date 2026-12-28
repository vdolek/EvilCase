# ADR-0062: Vlastní TypeScript kontroluje ESLint a Prettier, i v CI

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Vlastní soubory TypeScriptu hlídal jen překladač.

## Rozhodnutí

- Každý vlastní soubor TypeScriptu projde ESLintem s přísnými pravidly podle typů, bez varování,
  a Prettierem. Generovaný kód a knihovny se nekontrolují.
- Konfigurace je `eslint.config.ts` a `.prettierrc.json` v projektu frontendu; řádek má nejvýš 120
  znaků, řetězce jsou v jednoduchých uvozovkách.
- CI kontrolu spouští před sestavením krokem `dotnet r app-verify`.
- Nález se opraví v kódu, pravidlo se kvůli němu nevypíná.

## Zvažované alternativy

- **Jen překladač.** Dřívější stav. Nenajde nečekaný příslib, zbytečnou podmínku ani rozdílný formát.

## Důsledky

- Kontrola podle typů potřebuje verzi TypeScriptu, kterou podporuje typescript-eslint, proto nejde
  o verzi vždy nejnovější.

## Zdroje

- [`eslint.config.ts`](../../src/App/EvilCase.App/eslint.config.ts),
  [`package.json`](../../src/App/EvilCase.App/package.json)
- [`.github/workflows/CI.yml`](../../.github/workflows/CI.yml), [`global.json`](../../src/global.json)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
