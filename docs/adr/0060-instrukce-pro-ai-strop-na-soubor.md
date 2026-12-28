# ADR-0060: Instrukce pro AI jsou krátké, načítají se podle oblasti a CI hlídá délku jednoho souboru

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

[ADR-0030](0030-instrukce-pro-ai.md) dával vedle stropu na soubor i celkový strop. Celkový strop byl
vyčerpaný a každé schválené pravidlo ho muselo zvednout.

## Rozhodnutí

- Instrukce cílí jen na Claude Code. `CLAUDE.md` nese mapu řešení a příkazy a načítá se vždy.
- Pravidla žijí v `.claude/rules/`. Pravidla s oblastí se načítají až při čtení souboru z jejich
  oblasti, ostatní vždy. Skill se načte, až když se použije.
- Pravidlo říká, co dělat, a končí. Instrukce drží invarianty: žádný stav, historii ani
  skripty. Pravidlo žije v jednom souboru, ostatní na něj odkazují.
- Detail potřebný jen občas patří do `docs/` nebo README a pravidlo na něj odkazuje.
- `.claude/instruction-limits.json` dává strop 200 řádků na soubor, celkový strop není. Hlídá ho
  `Check-InstructionLimits.ps1` v CI a příkaz `dotnet r ai-check`.
- Review změny instrukce odpovídá i na otázku, jestli je instrukce potřeba.

## Zvažované alternativy

- **80 řádků na soubor a celkový strop.** Platilo podle ADR-0030.

## Důsledky

- Celkovou délku nehlídá nástroj, jen review.
- Jiné AI nástroje než Claude Code repozitář nepodporuje.

## Zdroje

- PR #924
- [`.claude/rules/instructions.md`](../../.claude/rules/instructions.md)
- [`.claude/instruction-limits.json`](../../.claude/instruction-limits.json)
- [`Check-InstructionLimits.ps1`](../../.github/scripts/Check-InstructionLimits.ps1)
