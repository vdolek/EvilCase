# ADR-0055: Výčty se ukládají a posílají jako text a kód nezávisí na číslech členů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Hodnota výčtu je v databázi, v API, v MCP, v exportu i v adrese stránky. Člen výčtu v C# má jméno
a číslo.

## Rozhodnutí

- Výčet se ukládá a posílá jako jméno svého členu.
- API číslo nepřijme. Text se čte jako výčet, jen když je přesným jménem jednoho členu včetně
  velikosti písmen; číslo, seznam jmen ani jiná velikost písmen neprojde.
- Z číselné hodnoty členu se neodvozuje žádný klíč (klíč zámku, mezipaměti ani úložiště, index
  barvy nebo palety).
- Pořadí deklarace smí rozhodovat jen o řazení.
- Explicitní čísla u členů výčtu se nevyžadují; pravidlo RCS1161 je vypnuté.

V databázi to drží nativní výčtové typy (ADR-0010).

Odvozené důvody:

- Hodnota je v databázi, v JSON i v exportu čitelná.
- Přeřazení nebo vložení členu nezmění uložená data.

## Zvažované alternativy

- **Čísla členů.**
- **Čísla členů zapsaná v kódu explicitně.**

Proti oběma stojí odvozené důvody výše.

Dřív platilo: nativní výčtové typy v databázi (ADR-0010) a převodník na jména u výčtů kontraktu.
Query string, argumenty nástrojů MCP a adresy stránek přijímaly i číslo, JSON i seznam jmen. Velikost písmen se nerozlišovala u JSON,
query stringu a adres stránek.

## Důsledky

- Přejmenování členu mění uložená data i rozhraní: databáze chce migraci, export i klienti API
  staré jméno neznají.
- Pořadí členů určuje pořadí hodnot výčtového typu v databázi a pořadí nabídek ve frontendu.
- Vlastní převodník JSON nedává generátorům schématu jména, takže je do OpenAPI a do nástrojů MCP
  doplňuje kód.

## Zdroje

- [SDD-005](../sdd/sdd-005-api-konvence.md)
- [ADR-0010](0010-nativni-vycty-postgresql.md)
- [`ContractEnumTests.cs`](../../src/Tests/EvilCase.Tests/Architecture/ContractEnumTests.cs)
- [`EnumName.cs`](../../src/Business/EvilCase.Domain/Enums/EnumName.cs)
- [`StrictJsonStringEnumConverter.cs`](../../src/Business/EvilCase.Domain/Json/StrictJsonStringEnumConverter.cs)
- [`EnumNameModelBinder.cs`](../../src/Api/EvilCase.Api/Binding/EnumNameModelBinder.cs)
