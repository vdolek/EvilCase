# ADR-0022: Test hlídá jen architekturu, bezpečnostní hranici, netriviální logiku, chování databáze a opravenou chybu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-30
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Testy frontendu měly asi 20 200 řádků a ověřovaly vykreslený výstup do podrobností. Další testy
opakovaly průchozí čtení a zápis a mapování DTO a část běžela nad falešným `DbContext` (PR #675).

## Rozhodnutí

- Test hlídá vrstvení nebo konvenci, kterou nevynutí analyzátor, bezpečnostní hranici, netriviální
  logiku, chování databáze nebo opravenou chybu. Jedno chování se testuje na jedné vrstvě.
- Netestuje se markup, třídy CSS, texty ani rozložení samy pro sebe, průchozí čtení a zápis,
  mapování DTO ani to, co vynutí kompilátor nebo analyzátor.
- Každá stránka má jeden smoke test vykreslení na režim a test každé logiky, kterou vlastní.
- Test, který sahá do databáze, běží na PostgreSQL a ověřuje vrácené řádky.
- Co ukáže až produkční sestavení, testuje Playwright
  ([ADR-0047](0047-testy-v-prohlizeci.md)).
- Změna chování v těchto kategoriích nese test.

Důvod potvrdil vlastník: údržba sady stála víc, než kolik chyb sada našla, a podrobné testy
vykreslení nezachytily žádnou skutečnou chybu.

## Zvažované alternativy

- **Podrobné testy vykreslení a kontrolerů.** Odstraněny; testy frontendu klesly asi na 7 000
  řádků (PR #675).
- **Falešný `DbContext` a ověřování textu SQL.** Dotaz ověřují řádky ze skutečné databáze; SQL se
  čte jen tam, kam výsledek nedosáhne (PR #411, #675).
- **Ruční test doubles pro všechno.** NSubstitute nahrazuje stub, který jen zaznamená argumenty
  a vrátí hodnotu; stavový fake zůstává ruční (PR #481).

## Důsledky

- Část chování, kterou kryly jen odstraněné testy, pokrytá není (PR #675).
- Testy potřebují Docker: PostgreSQL si spouštějí samy přes Testcontainers (PR #401).
- Test, který opakuje pokrytí nižší vrstvy, se maže (PR #825).

## Zdroje

- PR #401, #411, #481, #675, #825
- [`tests.md`](../../.claude/rules/tests.md), [`csharp.md`](../../.claude/rules/csharp.md)
  v `.claude/rules/`; [SDD-003](../sdd/sdd-003-testovani.md)
