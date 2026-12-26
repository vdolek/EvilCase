# ADR-0009: Razítka Created a Updated i historii změn píše databáze

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-09-15
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Každá entita nese `Created` a `Updated` a `Created` rozhoduje pořadí. Do tabulek se zapisuje
uložením entity, hromadnou změnou i SQL mimo EF. Po smazaném řádku v tabulce nic nezbude.

## Rozhodnutí

- `Created` a `Updated` plní trigger z hodin databáze, v okamžiku řádku, při každém UPDATE. Zápis
  obě pole neposílá a po uložení si je čte zpět.
- Zápis komentáře, souboru, verze souboru nebo přidělení štítku nastaví `Updated` spisu nebo
  úkonu, ke kterému patří.
- Každý zápis do tabulky, kterou SDD-018 jmenuje, zůstane jako řádek schématu `history`
  s operátorem a časem, aby šla přečíst i minulost smazaného řádku (PR #495). Historický řádek
  nejde změnit ani smazat.

## Zvažované alternativy

- **Razítka doplňuje aplikace.** Platilo do PR #370. Razítka píše databáze, aby je žádná cesta
  kódem nemohla nechat špatně (issue #368).
- **Čas transakce.** Platí čas řádku: seed píše strom v jedné transakci a pořadí drží `Created`.
- **`Updated` jen při skutečné změně; historie psaná aplikací.** SDD-018 volí každý UPDATE
  a databázi. Zdroje důvod neuvádějí.
- **Historie každé tabulky.** Refresh tokeny a jednorázové odkazy na soubor historii nemají:
  rotují nebo žijí deset minut a nesou hash (SDD-018).

## Důsledky

- Každý zápis do historizované tabulky zapisuje dvakrát; historie jen roste.
- Nová tabulka s razítky dostane trigger ve své migraci; sloupec přidaný do historizované tabulky
  se přidá i do jejího zrcadla.
- Dva souběžné zápisy nad týmž spisem nebo úkonem mohou skončit deadlockem; PostgreSQL pak jeden
  zruší (PR #718).

## Zdroje

- PR #370, #495, #718; issue #368
- [SDD-018](../sdd/sdd-018-prace-s-databazi.md), [SDD-015](../sdd/sdd-015-dashboard.md)
- [`.claude/rules/data.md`](../../.claude/rules/data.md), oddíl Migrations
