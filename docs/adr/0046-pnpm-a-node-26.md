# ADR-0046: Balíčky frontendu instaluje pnpm a sestavení běží na Node.js 26

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** odvozený

## Kontext

Balíčky frontendu instaloval npm na Node.js 22 ([ADR-0017](0017-knihovny-z-npm-typescript-a-nativni-css.md)).
Node.js 26 nemá corepack.

## Rozhodnutí

- Balíčky instaluje pnpm z `pnpm-lock.yaml`; verzi určuje `packageManager` v `package.json`.
  Image a hook ho instalují přes npm, CI akcí `pnpm/action-setup`.
- Sestavení, CI i image běží na Node.js 26. CI čte verzi z `src/App/EvilCase.App/.node-version`,
  image z tagu `node` v `Dockerfile`.
- Instalační skripty závislostí se nespouští; `pnpm-workspace.yaml` je vypíná po balíčcích
  a instalace selže na balíčku se skriptem, který tam uvedený není.
- Balíček, ze kterého sestavení přímo kopíruje soubory, je přímá závislost.

Přechod schválil vlastník, důvod zapsaný není. ADR ho odvozuje: image, CI i vývoj mají stejnou
hlavní verzi Node.js a instalační skripty závislostí jsou povolené nebo vypnuté jmenovitě.

## Zvažované alternativy

- **npm na Node.js 22.** Dřívější stav.

## Důsledky

- Vývoj potřebuje Node.js 26 nebo novější a pnpm.
- V `node_modules` jsou přímo jen přímé závislosti; licenci tranzitivní závislosti čte
  `build-libs.mjs` z místa, odkud ji vzal bundle.

## Zdroje

- [`package.json`](../../src/App/EvilCase.App/package.json),
  [`pnpm-workspace.yaml`](../../src/App/EvilCase.App/pnpm-workspace.yaml)
- [`Dockerfile`](../../Dockerfile), [`CI.yml`](../../.github/workflows/CI.yml),
  [`session-start.sh`](../../.claude/hooks/session-start.sh)
