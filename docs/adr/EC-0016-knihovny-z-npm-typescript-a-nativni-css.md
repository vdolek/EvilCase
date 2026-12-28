# EC-0016: Sestavení .NET vygeneruje aktiva z npm vedle Blazoru a hlídá licence

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-11-05
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Knihovny prohlížeče a písma ležely v repozitáři jako kopie (PR #614). Vlastní skripty byly
JavaScript, styly 17 samostatných stylopisů (PR #725, #728). Knihovny z npm a přísný TypeScript
určuje [SHR-0035](shared/SHR-0035-knihovny-prohlizece-z-npm.md).

## Rozhodnutí

- Sestavení .NET nainstaluje balíčky přes pnpm ([EC-0033](EC-0033-pnpm-a-node-26.md))
  a vygeneruje `wwwroot/lib`, `fonts`, `js` a `icons`; do repozitáře nepatří.
- Sestavení selže na balíčku s licencí mimo povolený seznam.
- Vlastní skripty jsou v `ts/`; typová chyba shodí sestavení.
- Styly jsou nativní CSS s vnořováním a kaskádovými vrstvami; esbuild je spojí do jednoho souboru.

Důvod potvrdil vlastník: knihovny má instalovat sestavení místo kopií v repozitáři, skripty mají
být plný TypeScript místo JavaScriptu s typovou kontrolou přes JSDoc a styly nativní CSS místo SCSS
nebo PostCSS.

## Zvažované alternativy

- **Kopie knihoven v repozitáři.** Dřívější stav; nahradilo ho vygenerování při sestavení (PR #614).
- **JavaScript s typovou kontrolou přes JSDoc, SCSS nebo PostCSS.** Vlastník zvolil plný
  TypeScript a nativní CSS.

## Důsledky

- Sestavení potřebuje Node.js ([EC-0033](EC-0033-pnpm-a-node-26.md)) a přístup k registru npm.
- Publikace image typy nekontroluje, CI ano (PR #725).
- Sešity a e-maily čte aplikace v .NET uvnitř WebAssembly, ne v JavaScriptu (PR #726, #727).

## Zdroje

- PR #614, #725, #726, #727, #728
- [`README.md`](../../README.md), [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`package.json`](../../src/App/EvilCase.App/package.json),
  [`build-libs.mjs`](../../src/App/EvilCase.App/build-libs.mjs)
