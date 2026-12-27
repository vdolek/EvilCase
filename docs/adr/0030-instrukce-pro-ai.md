# ADR-0030: Instrukce pro AI jsou krátké, načítají se podle oblasti a jejich délku hlídá CI

- **Stav:** Platí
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
- `.claude/instruction-limits.json` dává strop 200 řádků na soubor, celkový strop není. Hlídá ho
  `Check-InstructionLimits.ps1` v CI a příkaz `dotnet r ai-check`.
- Review změny instrukce odpovídá i na otázku, jestli je instrukce potřeba.

## Zvažované alternativy

- **Jeden vždy načítaný soubor pro více AI nástrojů.** Zabíral kontext každé session; PR #134
  ho rozdělil a podporu jiných nástrojů zrušil.
- **`CLAUDE.md` v adresářích zdrojů.** PR #143 je nahradil pravidly s oblastí
  v `.claude/rules/`; důvod neuvádí.
- **Instrukce, které opakují kód.** Co drží test, analyzér nebo kód sám, v instrukcích není
  (PR #229).
- **80 řádků na soubor a celkový strop, který zvedal každý nový soubor pravidel.** Platilo do
  2026-12-27. Celkový strop byl vyčerpaný a každé schválené pravidlo ho muselo zvednout.

## Důsledky

- Vždy načítaný text klesl o 81 % (PR #134).
- Celkovou délku nehlídá nástroj, jen review.
- Jiné AI nástroje než Claude Code repozitář nepodporuje.

## Zdroje

- PR #134, #143, #208, #229, #248, #375, #675
- [`CLAUDE.md`](../../CLAUDE.md)
- [`.claude/rules/instructions.md`](../../.claude/rules/instructions.md)
- [`.claude/instruction-limits.json`](../../.claude/instruction-limits.json)
- [`Check-InstructionLimits.ps1`](../../.github/scripts/Check-InstructionLimits.ps1)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
