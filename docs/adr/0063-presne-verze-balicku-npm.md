# ADR-0063: Balíčky npm mají přesné verze

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

`package.json` má říkat, co se opravdu používá.

## Rozhodnutí

- `package.json` jmenuje přesnou verzi každého balíčku. `savePrefix: ''` v `pnpm-workspace.yaml`
  zajistí, že ji tak zapíše i `pnpm add`.
- `engines` žádá Node.js `>=26`, `.node-version` je `26` a `packageManager` jmenuje verzi pnpm.
- Verze posouvá Dependabot ([ADR-0026](0026-aktualizace-zavislosti.md)).

## Zvažované alternativy

- **Rozsah v `package.json` a přesná verze jen v `pnpm-lock.yaml`.** `package.json` pak neříká,
  co se používá.

## Důsledky

- Každá aktualizace mění i `package.json`.

## Zdroje

- [`package.json`](../../src/App/EvilCase.App/package.json),
  [`pnpm-workspace.yaml`](../../src/App/EvilCase.App/pnpm-workspace.yaml)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
