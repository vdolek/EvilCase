# ADR-0037: Produktová smyčka staví vizi po jednom slice z issues označených loop

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-25
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Vize říká, co se staví; pořadí a kroky drží GitHub Issues, aby dokument nestárl s každým
dodaným slicem (PR #37). Smyčka, která z nich dělá pull requesty, má běžet bez obsluhy.

## Rozhodnutí

- `.claude/loop.md` spustí jedno kolo; specifikací je skill product-loop.
- Backlog jsou otevřená issues se štítkem `loop` bez `agent-in-progress`, `blocked`
  a `waiting-for-owner`, řazená podle priority a pak nejnižšího milníku. Prázdný backlog
  znamená nedělat nic.
- Kolo vede jeden slice. Otevřený pull request na větvi `loop/*` nebo `loop` issue
  s `agent-in-progress` start zastaví; pull request na jiné větvi ne.
- Slice je jeden pull request od databáze po UI, po kterém je aplikace použitelná, a je tak
  malý, že se dá zkontrolovat na telefonu. Prochází agenty podle ADR-0033.
- Kolo dál obslouží otevřené pull requesty na `loop/*`, zeptá se (ADR-0036) a pošle jednu
  krátkou českou zprávu.
- Sloučený pull request spouští další kolo hned. Hodiny jsou záloha: hodinová Routine vázaná
  na session, nikdy `CronCreate`.
- Backlog z vize jednorázově zakládá skill bootstrap-backlog, jen na žádost vlastníka.

## Zvažované alternativy

- **Více sliců najednou.** Platilo pět nezávislých pull requestů (PR #172), pak dva až tři
  slicy na kolo (PR #229). PR #412 zavedl jeden; proč, zdroje neuvádějí.
- **`CronCreate` po půlhodině.** Úlohy v tomto prostředí nepřežily do dalšího spuštění;
  Routine přežije restart session a nejde pod hodinu (PR #109).
- **Jen hodiny.** Na žádost vlastníka spouští další kolo už sloučení (PR #422).
- **Roadmapa ve vizi.** Stárla by s každým dodaným slicem (PR #37).

## Důsledky

- Propustnost smyčky určuje, jak rychle vlastník kontroluje a slučuje.
- Běh bez obsluhy potřebuje předem povolený server plánovače; bez něj uvázl na dotazu na
  oprávnění (PR #258).
- Mrtvý běh kolo pozná po třech hodinách, nebo když žádný agent nepíše, a uklidí ho.

## Zdroje

- PR #37, #109, #172, #229, #258, #412, #422
- [`.claude/loop.md`](../../.claude/loop.md), [`.claude/settings.json`](../../.claude/settings.json)
- [`product-loop/SKILL.md`](../../.claude/skills/product-loop/SKILL.md)
- [`bootstrap-backlog/SKILL.md`](../../.claude/skills/bootstrap-backlog/SKILL.md)
- [vize](../product/vision.md), [`slice.md`](../../.github/ISSUE_TEMPLATE/slice.md)
