# ADR-0051: Podporují se poslední verze Chrome, Edge a Safari; přístupnost ani výkon se neřeší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Frontend a UI
- **Důvod:** odvozený

## Kontext

Aplikace běží v prohlížeči na desktopu i na mobilu
([ADR-0018](0018-desktop-primarni-mobil-plnohodnotny.md)). Testy v prohlížeči běží v Playwrightu
v desktopovém a mobilním projektu ([ADR-0047](0047-testy-v-prohlizeci.md)).

## Rozhodnutí

- Podporují se poslední verze Chrome, Edge a Safari, včetně Safari na iPhonu.
- Testy v prohlížeči běží jen v Chromiu.
- Přístupnost se neřeší a aplikace nemusí splňovat žádné požadavky na ni.
- Výkon se neměří.

Rozhodl vlastník, důvod zapsaný není. Volbu jen Chromia pro testy ADR
odvozuje z toho, že na Chromiu stojí Chrome i Edge.

## Zvažované alternativy

Zdroje žádné neuvádějí.

## Důsledky

- Aplikace smí použít funkci, kterou mají poslední verze všech tří prohlížečů.
- Chybu, která se projeví jen v Safari nebo jen v Edge, testy nezachytí.
- Žádný test ani kontrola nehlídá přístupnost ani rychlost.

## Zdroje

- [`playwright.config.ts`](../../src/App/EvilCase.App/playwright.config.ts)
