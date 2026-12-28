# ADR-0047: Testy v prohlížeči běží v Playwrightu proti produkčnímu sestavení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Testování a kvalita
- **Důvod:** odvozený

## Kontext

Testy v `Tests/EvilCase.Tests` běží proti testovacímu serveru. Start publikované aplikace pod
Content Security Policy, ořezané sestavení WebAssembly a tok přes stránky neověří
([SHR-0011](shared/SHR-0011-kod-a-testy.md)).

## Rozhodnutí

- Playwright spouští testy ze `src/App/EvilCase.App/e2e` proti hostu publikovanému v konfiguraci
  Release, v prostředí Production a nad PostgreSQL z `deploy/docker-compose.dev.yml`.
- Testy běží v desktopovém a mobilním projektu.
- Sada obsahuje jen to, co ukáže až produkční sestavení: přihlášení a odhlášení, start aplikace pod
  bezpečnostními hlavičkami bez chyb v konzoli a tok nový spis, nový úkon, nahrání PDF a náhled.
  Samotné hlavičky testuje testovací server.
- Testy sdílejí relaci z jednoho přihlášení a běží po jednom: každé načtení stránky vymění refresh
  token. Test, jehož relaci host odmítne, se přihlásí znovu.
- Sadu spouští `dotnet r e2e`, lokálně i v CI.

Testy v prohlížeči schválil vlastník, důvod zapsaný není. ADR ho odvozuje z toho, co testovací
server neukáže.

## Zvažované alternativy

- **Jen testy proti testovacímu serveru.** Dřívější stav.
- **Přihlášení v každém testu.** Host povoluje pět přihlášení za minutu z jedné adresy.

## Důsledky

- `dotnet r ci` a CI trvají déle o publikaci hostu a běh v prohlížeči.
- Lokální běh potřebuje vývojový PostgreSQL a Chromium.
- Databáze `evilcase_e2e` si data mezi běhy ponechává, testy proto nepředpokládají prázdnou.

## Zdroje

- [`playwright.config.ts`](../../src/App/EvilCase.App/playwright.config.ts),
  [`e2e`](../../src/App/EvilCase.App/e2e/)
- [`CI.yml`](../../.github/workflows/CI.yml), [`global.json`](../../src/global.json)
