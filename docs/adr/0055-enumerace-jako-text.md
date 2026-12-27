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
- API a MCP čtou enumeraci standardní cestou frameworku: `JsonStringEnumConverter` bez čísel v JSON,
  výchozí vazba v query stringu. Neznámá hodnota neprojde.
- Frontend čte enumeraci z adresy stránky a z ovládacích prvků jen jako přesné jméno jednoho členu.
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
- **Vlastní převodník a vazba, které berou jen přesné jméno jednoho členu.** Vlastník je odmítl, na
  běžnou věc stačí framework.

Proti prvním dvěma stojí odvozené důvody výše.

Dřív platilo: nativní typy `enum` v databázi (ADR-0010) a převodník na jména u enumerací kontraktu.
Argumenty nástrojů MCP a adresy stránek přijímaly i číslo; adresy stránek nerozlišovaly velikost
písmen.

## Důsledky

- Přejmenování členu mění uložená data i rozhraní: databáze chce migraci, export i klienti API
  staré jméno neznají.
- Pořadí členů určuje pořadí hodnot typu `enum` v databázi a pořadí nabídek ve frontendu.
- API a MCP přijmou jméno i s jinou velikostí písmen a seznam jmen oddělených čárkou, který se spojí
  v jinou hodnotu. Query string přijme i číslo existujícího členu. Aplikace posílá přesná jména.

## Zdroje

- [SDD-005](../sdd/sdd-005-api-konvence.md)
- [ADR-0010](0010-nativni-enumerace-postgresql.md)
- [`ContractEnumTests.cs`](../../src/Tests/EvilCase.Tests/Architecture/ContractEnumTests.cs)
- [`EnumName.cs`](../../src/Business/EvilCase.Domain/Enums/EnumName.cs)
- [`StrictJsonStringEnumConverter.cs`](../../src/Business/EvilCase.Domain/Json/StrictJsonStringEnumConverter.cs)
- [`McpJson.cs`](../../src/Api/EvilCase.Api/Mcp/McpJson.cs)
