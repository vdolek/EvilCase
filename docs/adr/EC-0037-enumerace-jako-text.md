# EC-0037: Frontend čte enumeraci jen jako přesné jméno

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

S enumerací se pracuje jako s textem ([SHR-0020](shared/SHR-0020-enumerace-je-text.md)). Hodnota je
v databázi, v API, v MCP, v exportu i v adrese stránky.

## Rozhodnutí

- Frontend čte enumeraci z adresy stránky a z ovládacích prvků jen jako přesné jméno jednoho členu.

## Zvažované alternativy

- **Přijímat i číslo členu.** Dřív adresy stránek i argumenty MCP přijímaly i číslo; adresy
  stránek nerozlišovaly velikost písmen.

## Důsledky

- Přejmenování členu mění i MCP a export.

## Zdroje

- [SDD-005](../sdd/sdd-005-api-konvence.md)
- [EC-0009](EC-0009-nativni-enumerace-postgresql.md)
- [`ContractEnumTests.cs`](../../src/Tests/EvilCase.Tests/Architecture/ContractEnumTests.cs)
- [`EnumName.cs`](../../src/Business/EvilCase.Domain/Enums/EnumName.cs)
