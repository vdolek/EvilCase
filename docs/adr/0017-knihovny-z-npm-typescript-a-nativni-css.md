# ADR-0017: Knihovny prohlížeče instaluje npm při sestavení; vlastní skripty jsou TypeScript a styly nativní CSS

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-11-05
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Knihovny prohlížeče a písma ležely v repozitáři jako kopie (PR #614). Vlastní skripty byly
JavaScript, styly 17 samostatných stylopisů (PR #725, #728). CSP povoluje jen vlastní origin.

## Rozhodnutí

- Knihovny a písma jsou závislosti npm s přesnými verzemi. Sestavení .NET spustí `npm ci`
  a vygeneruje `wwwroot/lib`, `fonts`, `js` a `icons`; do repozitáře nepatří.
  Instalaci přes npm a verzi Node.js nahrazuje [ADR-0046](0046-pnpm-a-node-26.md).
- Sestavení selže na balíčku s licencí mimo povolený seznam.
- Vlastní skripty jsou striktní TypeScript v `ts/`; typová chyba shodí sestavení.
- Styly jsou nativní CSS s vnořováním a kaskádovými vrstvami; esbuild je spojí do jednoho souboru.
- Vše servíruje aplikace sama, bez CDN.

Důvod potvrdil vlastník: knihovny má instalovat npm při sestavení místo kopií v repozitáři,
skripty mají být plný TypeScript místo JavaScriptu s typovou kontrolou přes JSDoc a styly nativní
CSS místo SCSS nebo PostCSS.

## Zvažované alternativy

- **Kopie knihoven v repozitáři.** Dřívější stav; nahradil ho npm při sestavení (PR #614).
- **JavaScript s typovou kontrolou přes JSDoc, SCSS nebo PostCSS.** Vlastník zvolil plný
  TypeScript a nativní CSS.
- **CDN.** Vylučuje ho CSP: `script-src`, `style-src` i `font-src` povolují jen vlastní
  origin.

## Důsledky

- Sestavení potřebuje Node.js ([ADR-0046](0046-pnpm-a-node-26.md)) a přístup k registru npm.
- Publikace image typy nekontroluje, CI ano (PR #725).
- Sešity a e-maily čte aplikace v .NET uvnitř WebAssembly, ne v JavaScriptu (PR #726, #727).

## Zdroje

- PR #614, #725, #726, #727, #728
- [`README.md`](../../README.md), [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`package.json`](../../src/App/EvilCase.App/package.json),
  [`build-libs.mjs`](../../src/App/EvilCase.App/build-libs.mjs)
- [`SecurityHeadersMiddleware.cs`](../../src/EvilCase.Host/SecurityHeadersMiddleware.cs)
