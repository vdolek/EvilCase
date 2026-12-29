# EC-0045: Hash hesla leží ve vlastní tabulce bez historie

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Tabulka `Users` je historizovaná ([EC-0008](EC-0008-razitka-a-historie-v-databazi.md)). Každá změna
hesla v historii nechávala starý hash a historii nejde změnit ani smazat. Únik databáze nebo zálohy
by tak prozradil i hashe hesel, která uživatel už nepoužívá.

## Rozhodnutí

- Hash hesla má vlastní tabulku `UserPasswords` bez historie, stejně jako zašifrovaný API klíč AI
  ([EC-0044](EC-0044-api-klic-ai-zasifrovany-v-databazi.md)). Nahrazený hash po sobě nic nenechá.
- Tabulka stojí mimo tenant: přihlášení hash čte dřív, než tenant zná.
- Migrace, která tabulku zakládá, hashe uložené v historii `Users` přepíše prázdnou hodnotou, jejich
  sloupec smaže a obě tabulky přepíše na disk znovu (`VACUUM FULL`), aby hodnoty nezůstaly ani
  v mrtvých řádcích.

## Zvažované alternativy

- **Hash zůstane v `Users` a historie ho přestane zapisovat.** Menší změna. Vlastník zvolil stejné
  řešení jako u API klíče AI.
- **Staré hashe v historii nechat.** Vlastník chtěl, aby je migrace smazala.

## Důsledky

- Přihlášení a změna hesla čtou hash zvlášť od uživatele.
- Zálohy databáze a WAL pořízené před migrací staré hashe dál obsahují.
- Zapomenuté heslo se v databázi mění v `UserPasswords`
  ([`deploy/README.md`](../../deploy/README.md)).

## Zdroje

- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md), [SDD-018](../sdd/sdd-018-prace-s-databazi.md)
- [`src/Data/EvilCase.Data/Entities/UserPassword.cs`](../../src/Data/EvilCase.Data/Entities/UserPassword.cs)
