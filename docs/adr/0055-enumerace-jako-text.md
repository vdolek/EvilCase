# ADR-0055: Enumerace se ukládají a posílají jako text a kód nezávisí na číslech členů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Hodnota enumerace je v databázi, v API, v MCP, v exportu i v adrese stránky. Člen enumerace v C# má
jméno a číslo.

## Rozhodnutí

- Enumerace se ukládá a posílá jako jméno svého členu.
- API číslo nepřijme. Text se čte jako enumerace, jen když je přesným jménem jednoho členu včetně
  velikosti písmen; číslo, seznam jmen ani jiná velikost písmen neprojde.
- Z číselné hodnoty členu se neodvozuje žádný klíč (klíč zámku, mezipaměti ani úložiště, index
  barvy nebo palety).
- Pořadí deklarace smí rozhodovat jen o řazení.
- Explicitní čísla u členů enumerace se nevyžadují; pravidlo RCS1161 je vypnuté.

V databázi to drží nativní typy `enum` (ADR-0010).

Odvozené důvody:

- Hodnota je v databázi, v JSON i v exportu čitelná.
- Přeřazení nebo vložení členu nezmění uložená data.

## Zvažované alternativy

- **Čísla členů.**
- **Čísla členů zapsaná v kódu explicitně.**

Proti oběma stojí odvozené důvody výše.

Dřív platilo: nativní typy `enum` v databázi (ADR-0010) a převodník na jména u enumerací kontraktu.
Query string, argumenty nástrojů MCP a adresy stránek přijímaly i číslo, JSON i seznam jmen. Velikost písmen se nerozlišovala u JSON,
query stringu a adres stránek.

## Důsledky

- Přejmenování členu mění uložená data i rozhraní: databáze chce migraci, export i klienti API
  staré jméno neznají.
- Pořadí členů určuje pořadí hodnot typu `enum` v databázi a pořadí nabídek ve frontendu.
- Vlastní převodník JSON nedává generátorům schématu jména, takže je do OpenAPI a do nástrojů MCP
  doplňuje kód.

## Zdroje

- [SDD-005](../sdd/sdd-005-api-konvence.md)
- [ADR-0010](0010-nativni-enumerace-postgresql.md)
- [`ContractEnumTests.cs`](../../src/Tests/EvilCase.Tests/Architecture/ContractEnumTests.cs)
- [`EnumName.cs`](../../src/Business/EvilCase.Domain/Enums/EnumName.cs)
- [`StrictJsonStringEnumConverter.cs`](../../src/Business/EvilCase.Domain/Json/StrictJsonStringEnumConverter.cs)
- [`EnumNameModelBinder.cs`](../../src/Api/EvilCase.Api/Binding/EnumNameModelBinder.cs)
