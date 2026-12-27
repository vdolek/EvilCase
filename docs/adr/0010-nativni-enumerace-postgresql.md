# ADR-0010: Enumerace jsou v databázi nativní typy `enum` PostgreSQL

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-17
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Entity nesou enumerace: stav spisu, směr a stav úkonu, druh kontaktu, barvu štítku a další. Sloupec
enumerace má jít přečíst přímo v databázi a nemá přijmout hodnotu, kterou enumerace nezná.

## Rozhodnutí

Každá enumerace entity je v databázi vlastní typ `enum` PostgreSQL. Typ se jmenuje jako enumerace
v C# a jeho hodnoty jsou jména členů v pořadí deklarace. Stejné typy nesou i zrcadlové sloupce
historie (ADR-0009).

## Zvažované alternativy

- **Jména členů ve sloupci `varchar`.** Tak byly enumerace uložené dřív. Nativní typ se čte
  v databázi stejně jako na drátě a jinou hodnotu databáze odmítne (SDD-007).

## Důsledky

- Řazení podle sloupce enumerace jde pořadím deklarace, ne abecedou.
- Odvozeno: nový člen enumerace znamená migraci, která hodnotu do typu přidá; hodnoty typu deklaruje
  model, takže jeho změna migraci vyžádá.
- Kontext z továrny pro návrhový čas, který dostane připojovací řetězec až dodatečně, sloupce
  enumerací nečte ani nezapisuje.
- Konvenční test modelu hlídá typy a pořadí hodnot; test migrace hlídá, že uložená jména převod
  přežila.

## Zdroje

- PR #808
- [SDD-007](../sdd/sdd-007-domenovy-model.md), oddíl Společné vlastnosti
- [`ModelConventionTests.cs`](../../src/Tests/EvilCase.Tests/Data/Model/ModelConventionTests.cs)
- [`NativeEnumsMigrationTests.cs`](../../src/Tests/EvilCase.Tests/Data/NativeEnumsMigrationTests.cs)
