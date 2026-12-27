# ADR-0052: Dohled, upozorňování a návrat ke starší verzi po migraci databáze se zatím neřeší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Nasazení a provoz
- **Důvod:** odvozený

## Kontext

Aplikace vyváží logy a trasy přes OTLP, když to prostředí nastaví
([ADR-0029](0029-telemetrie-pres-opentelemetry.md)), a nabízí kontroly zdraví `/health/live`
a `/health/ready`. Schéma databáze migruje aplikace při startu
([ADR-0007](0007-postgresql-pres-ef-core.md)).

## Rozhodnutí

- Dohled nad během a upozorňování na chyby nebo výpadek se zatím neřeší.
- Návrat ke starší verzi aplikace po migraci databáze se zatím neřeší. Migrace mají jen směr
  vpřed.

Rozhodl vlastník, důvod zapsaný není. ADR ho odvozuje z rozsahu nasazení
([ADR-0001](0001-prvni-pouzitelny-zaklad.md)).

## Zvažované alternativy

Zdroje žádné neuvádějí.

## Důsledky

- Výpadek nebo chybu nikdo automaticky neohlásí; ukáže se v logu nebo uživateli.
- Starší image proti schématu migrovanému novější verzí nemusí fungovat. Chyba po migraci se
  opravuje novou verzí.

## Zdroje

- [`deploy/README.md`](../../deploy/README.md)
