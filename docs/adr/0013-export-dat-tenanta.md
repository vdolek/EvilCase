# ADR-0013: Data tenanta jdou ručně exportovat do ZIP ve vlastním verzovaném formátu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-30
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Data tenanta leží v databázi a v úložišti souborů aplikace. Uživatel je má dostat ven celá, jako
dokumenty čitelné i bez aplikace a bez repozitáře; import jde doplnit později (issue #674,
PR #851).

## Rozhodnutí

- Každý přihlášený uživatel tenanta stáhne ručně jeden ZIP se vším, co tenant drží: spisy se
  stromem podřízených spisů, úkony, komentáře, soubory s verzemi, kontakty a štítky.
- Archiv se posílá průběžně, z jednoho snímku databáze a bez limitu velikosti.
- Dokumenty JSON mají vlastní verzovaný formát se schématy v `docs/export/v1/`; stejná schémata
  nese i archiv. Přidané pole ani položka verzi nezvýší, každá jiná změna struktury ano.
- Popisy polí ve schématech exportu jsou anglicky.
- Export nenese historii změn, smazané záznamy, uživatele, refresh tokeny ani data jiných tenantů.
- Import, plánovaný export, rotace, ukládání exportů a archiv s heslem nejsou.

## Zvažované alternativy

- **Kontrakt API jako formát.** Platí vlastní dokumenty exportu, aby se kontrakt API mohl měnit
  bez změny formátu (SDD-022).
- **Příprava na pozadí a odkaz ke stažení.** Platí průběžné stažení. Zdroje důvod neuvádějí.
- **Plochý seznam dokumentů.** SDD-022 volí složky podle stromu spisů. Zdroje důvod neuvádějí.
- **Export jen pro správce.** Platí každý uživatel tenanta. Zdroje důvod neuvádějí.

## Důsledky

- Čtenář archivu nepotřebuje repozitář: schémata nese archiv s sebou (PR #851).
- Dokumenty exportu se udržují vedle kontraktu API; změna jejich struktury zvyšuje verzi formátu
  i schémat.
- Verze souboru, jejíž obsah na disku chybí, export nezastaví; dokument ji označí `missing`.
- Aplikace z archivu data nenačte.

## Zdroje

- PR #681, #706, #851; issue #674
- [SDD-022](../sdd/sdd-022-export.md), oddíly Rozsah, Dokumenty JSON a Rozhodnutí
- [`docs/export/v1/`](../export/v1/)
- [`src/Business/EvilCase.Business/Export/`](../../src/Business/EvilCase.Business/Export/)
