# ADR-0046: Instalační skripty závislostí jsou vypnuté jmenovitě; CI a image čtou Node.js odtud

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** odvozený

## Kontext

Balíčky frontendu instaloval npm na Node.js 22. Node.js 26 nemá corepack. Verze Node.js, pnpm
a balíčků určuje [SHR-0023](shared/SHR-0023-presne-verze-balicku.md).

## Rozhodnutí

- Balíčky instaluje pnpm z `pnpm-lock.yaml`; verzi určuje `packageManager` v `package.json`.
  Image a hook ho instalují přes npm, CI akcí `pnpm/action-setup`.
- CI čte verzi Node.js z `src/App/EvilCase.App/.node-version`, image z tagu `node` v `Dockerfile`.
- Instalační skripty závislostí se nespouští; `pnpm-workspace.yaml` je vypíná po balíčcích
  a instalace selže na balíčku se skriptem, který tam uvedený není.
- Balíček, ze kterého sestavení přímo kopíruje soubory, je přímá závislost.

Přechod schválil vlastník, důvod zapsaný není. ADR ho odvozuje: instalační skripty závislostí jsou
povolené nebo vypnuté jmenovitě.

## Zvažované alternativy

- **npm na Node.js 22.** Dřívější stav.

## Důsledky

- V `node_modules` jsou přímo jen přímé závislosti; licenci tranzitivní závislosti čte
  `build-libs.mjs` z místa, odkud ji vzal bundle.

## Zdroje

- PR #794
- [`package.json`](../../src/App/EvilCase.App/package.json),
  [`pnpm-workspace.yaml`](../../src/App/EvilCase.App/pnpm-workspace.yaml)
- [`Dockerfile`](../../Dockerfile), [`CI.yml`](../../.github/workflows/CI.yml),
  [`session-start.sh`](../../.claude/hooks/session-start.sh)
