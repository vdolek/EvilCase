# ADR-0036: Nejasnost je otázka vlastníkovi v konverzaci, ne issue; dotčený úkol čeká na odpověď

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-30
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Agent při práci naráží na místa, která issue, vize ani SDD nerozhodují. Dřív z každého udělal
rozhodovací issue a pokračoval v jiné práci (PR #37, #81).

## Rozhodnutí

- Cokoli nejasného je otázka vlastníkovi v konverzaci, nikdy GitHub issue. Každá otázka je
  vlastní zpráva s `PushNotification`.
- Úkol, kterého se otázka týká, čeká na odpověď; ostatní práce pokračuje.
- Subagent otázku vrací, ve workflow v poli `question`; ptá se orchestrátor. Otázka zastaví
  nový slice dřív, než vznikne pull request.
- Smyčka otázku položí v konverzaci a zároveň ji napíše jako komentář k issue nebo pull
  requestu, který drží. Ten dostane `waiting-for-owner` a do odpovědi na něm nikdo nepracuje.
- Odpověď je vlastníkova zpráva v konverzaci nebo jeho komentář na položce.
- Agent se ptá na to, co je nejasné, ne o svolení.

Důvod potvrdil vlastník: otázky v issues se k němu spolehlivě nedostaly a práce pokračovala
bez odpovědi.

## Zvažované alternativy

- **Rozhodovací issue a smyčka, která nečeká.** Platilo od PR #37 a #81; PR #691 šablonu
  rozhodovacího issue odstranil.
- **Otázka v konverzaci, na kterou čeká celé kolo.** Vlastník nepoznal, zda kolo pracuje, nebo
  čeká na něj (PR #81). Dnes čeká jen dotčený úkol.

## Důsledky

- Otázka blokuje jen svůj úkol; štítek `waiting-for-owner` ukazuje, co na vlastníka čeká.
- Otázka i odpověď zůstanou jako komentáře u položky, které se týkají.
- Bez odpovědi vlastníka úkol stojí.

## Zdroje

- PR #37, #81, #252, #691
- [`.claude/rules/agents.md`](../../.claude/rules/agents.md)
- [`product-loop/SKILL.md`](../../.claude/skills/product-loop/SKILL.md), oddíl Ask, then wait
- [`slice-pipeline.js`](../../.claude/skills/product-loop/slice-pipeline.js)
