# ADR-0030: Instrukce pro AI jsou krátké, načítají se podle oblasti a jejich délku hlídá CI

- **Stav:** Nahrazeno SHR-0019
- **Datum rozhodnutí:** 2026-08-04
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Instrukce pro agenty byly jeden soubor o 5 785 slovech, který se načítal do každé session; 35 %
z něj popisovalo chod smyčky, ne kód, a sedmnáct pravidel stálo ve dvou a více souborech
(PR #134). Styl instrukcí agent přenášel do každého pull requestu (PR #229).

## Rozhodnutí

- Instrukce cílí jen na Claude Code. `CLAUDE.md` nese mapu řešení a příkazy a načítá se vždy.
- Pravidla žijí v `.claude/rules/`. Pravidla o agentech, GitHubu, instrukcích, obrazovkách, postupu
  práce, testech a psaní se načítají vždy; pravidla pro API, frontend, autentizaci, vrstvy, kód a data až při čtení
  souboru z jejich oblasti. Skill se načte, až když se použije.
- Pravidlo říká, co dělat, a končí. Instrukce drží invarianty: žádný stav, historii ani
  skripty. Pravidlo žije v jednom souboru, ostatní na něj odkazují.
- Detail potřebný jen občas patří do `docs/` nebo README a pravidlo na něj odkazuje.
- `.claude/instruction-limits.json` dává strop 80 řádků na soubor a 428 celkem přes každý
  `CLAUDE.md` a `.claude/**/*.md`. Hlídá ho `Check-InstructionLimits.ps1` v CI a příkaz
  `dotnet r ai-check`.
- Nový soubor pravidel zvedne součet o svou délku; jinak se krátí jinde. Výš se limit zvedne jen
  o řádky pravidel, která schválil vlastník ([SHR-0007](../shared/SHR-0007-ci-a-zavislosti.md)).

## Zvažované alternativy

- **Jeden vždy načítaný soubor pro více AI nástrojů.** Zabíral kontext každé session; PR #134
  ho rozdělil a podporu jiných nástrojů zrušil.
- **`CLAUDE.md` v adresářích zdrojů.** PR #143 je nahradil pravidly s oblastí
  v `.claude/rules/`; důvod neuvádí.
- **Instrukce, které opakují kód.** Co drží test, analyzér nebo kód sám, v instrukcích není
  (PR #229).

## Důsledky

- Vždy načítaný text klesl o 81 % (PR #134).
- Nové pravidlo znamená zkrátit jiné; delší výklad musí do `docs/` nebo README.
- Limit porušený už na základní větvi shodí jen změnu, která ho dál zvětšuje (PR #375).
- Jiné AI nástroje než Claude Code repozitář nepodporuje.

## Zdroje

- PR #134, #143, #208, #229, #248, #375, #675
- [`CLAUDE.md`](../../../CLAUDE.md)
- [`.claude/rules/instructions.md`](../../../.claude/rules/instructions.md)
- [`.claude/instruction-limits.json`](../../../.claude/instruction-limits.json)
- [`Check-InstructionLimits.ps1`](../../../.github/scripts/Check-InstructionLimits.ps1)
