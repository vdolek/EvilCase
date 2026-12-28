# ADR-0028: Staging načítá vzorová data

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-24
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace má produkci a staging ([SHR-0009](shared/SHR-0009-produkce-a-staging.md)).

## Rozhodnutí

- Staging načítá vzorová data.
- Mimo Production ukazuje aplikace název prostředí v horní liště.

## Zvažované alternativy

Zdroje žádné neuvádějí.

## Důsledky

- Druhý stack na témže hostiteli potřebuje vlastní název projektu, jinak nahradí první.

## Zdroje

- PR #881, #882
- [`deploy/README.md`](../../deploy/README.md), oddíl Stack Compose
- [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml)
- [SDD-001](../sdd/sdd-001-architektura.md), oddíl Konfigurace
