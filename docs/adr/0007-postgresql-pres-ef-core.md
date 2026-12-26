# ADR-0007: Stav drží PostgreSQL přes EF Core bez repozitářů; schéma migruje aplikace při startu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-01
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Aplikace potřebuje jedno úložiště stavu a cestu, kterou se k němu dostane schéma, jaké sestavení
očekává. Požadavek nesmí dojít ke schématu jiné verze. PostgreSQL a EF Core jsou v repozitáři od
prvního commitu.

## Rozhodnutí

- Stav drží PostgreSQL 18 nebo novější; model a migrace jsou EF Core.
- Aplikace čte a zapisuje přes jeden kontext na požadavek, vždy přes typovaný `DbSet` entity nebo
  mapovanou SQL funkci. Repozitář per entita není.
- Host před prvním požadavkem doplní chybějící migrace. Neúspěšná migrace ani nedostupný server
  aplikaci nespustí; start se neopakuje.
- Přepínač `MigrateOnStartup` je zapnutý. Vypíná se tam, kde se schéma vydává zvlášť; k tomu CI
  publikuje idempotentní `database.sql`.
- Řetěz migrací začíná u `Init` a jen roste; vydaná migrace se nepřepisuje.

## Zvažované alternativy

- **Repozitář per entita.** SDD-018 ho zamítá. Zdroje důvod neuvádějí.
- **Schéma vydávané vždy zvlášť.** Zůstává za přepínačem. Výchozí je migrace při startu, aby
  požadavek nikdy nedošel ke schématu, které sestavení nečeká (PR #27).
- **Jiná databáze nebo jiné ORM.** Zdroje žádnou alternativu ani důvod volby neuvádějí.

## Důsledky

- Nasazení nemá zvláštní krok migrace; `/health/live` odpoví až po migracích.
- Repliky, které startují současně, na sebe čekají na zámku migrací EF Core.
- Role v připojovacím řetězci musí umět `CREATE EXTENSION` a `CREATE SCHEMA`.
- Odvozeno: návrat ke staršímu image schéma nevrátí; postup návratu zdroje nepopisují.

## Zdroje

- PR #27, #330, #779
- [SDD-018](../sdd/sdd-018-prace-s-databazi.md), oddíly Přístup ke kontextu, Migrace a Rozhodnutí
- [SDD-007](../sdd/sdd-007-domenovy-model.md), oddíl Migrace
- [`.claude/rules/data.md`](../../.claude/rules/data.md)
- [`deploy/README.md`](../../deploy/README.md), oddíly Several replicas a Compose stack
