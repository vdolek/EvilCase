# ADR-0059: Otázka vlastníkovi jde do konverzace, ne do issue; dotčený úkol čeká na odpověď

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Agent při práci naráží na místa, která issue ani SDD nerozhodují.
[ADR-0036](0036-otazky-vlastnikovi-v-konverzaci.md) k tomu popisoval i postup subagentů, které už
povinné nejsou ([ADR-0058](0058-ai-pracuje-v-hlavnim-checkoutu.md)).

## Rozhodnutí

- Cokoli nejasného je otázka vlastníkovi v konverzaci, nikdy GitHub issue. Každá otázka je
  vlastní zpráva s `PushNotification`.
- Úkol, kterého se otázka týká, čeká na odpověď; ostatní práce pokračuje.
- Odpověď je vlastníkova zpráva v konverzaci nebo jeho komentář na položce.
- Agent se ptá na to, co je nejasné, ne o svolení.

## Zvažované alternativy

- **Rozhodovací issue a práce, která nečeká.** Otázky v issues se k vlastníkovi spolehlivě
  nedostaly a práce pokračovala bez odpovědi.

## Důsledky

- Otázka blokuje jen svůj úkol.
- Bez odpovědi vlastníka úkol stojí.

## Zdroje

- [`CLAUDE.md`](../../CLAUDE.md), [`.claude/rules/instructions.md`](../../.claude/rules/instructions.md)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
