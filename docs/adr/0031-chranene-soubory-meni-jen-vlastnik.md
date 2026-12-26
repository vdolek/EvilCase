# ADR-0031: CLAUDE.md, .claude/** a vizi mění jen vlastník; SDD mění agent se změnou chování

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-16
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Agenti mění repozitář samostatně; instrukce jim říkají jak a vize co. Pravidlo o tom, kdo je
smí měnit, se několikrát změnilo: agent `.claude/**` needitoval vůbec (PR #229), pak směl
opravit instrukci, kterou kód vyvrátil (PR #257), nakonec dostaly instrukce, vize i SDD zámek
(PR #376).

## Rozhodnutí

- `CLAUDE.md`, `.claude/**` a `docs/product/vision.md` se mění jen na výslovnou žádost
  vlastníka: `touch .claude/allow-meta-edits`, úprava, smazání příznaku. Příznak git ignoruje.
- Hook `Deny-MetaEdit.ps1` bez příznaku odmítne nástroje Edit, MultiEdit, Write a NotebookEdit
  do chráněných cest checkoutu. Worktree je vlastní checkout s vlastním příznakem.
- SDD mění agent sám, v commitu změny chování, kterou SDD popisuje.
- Kód, který vyvrací instrukci, vizi nebo SDD nad rámec té změny, je otázka vlastníkovi
  (ADR-0036). Co ukazuje kód, se do instrukcí nepíše.
- Úpravu SDD, o kterou issue nežádá, bere reviewer jako otázku.

Důvod potvrdil vlastník: instrukce určují chování každé další session a vize to, co se staví,
proto je mění jen on; SDD popisuje chování kódu, proto se mění s ním.

## Zvažované alternativy

- **Agent opraví vyvrácenou instrukci v témže commitu.** Platilo od PR #257; PR #376 to
  nahradil zámkem.
- **Zámek i na SDD.** Platil od PR #376; PR #807 SDD uvolnil.

## Důsledky

- Rozpor mezi kódem a instrukcí trvá, dokud vlastník neodpoví.
- Hook hlídá jen nástroje pro úpravu souborů; zápis přes shell nezachytí, ten drží pravidlo.
- Hook při nečitelném vstupu volání povolí a mimo git checkout nezasahuje (PR #385).
- Prompty workflow příznak zakazují; výjimkou je vlastníkovo rozhodnutí měnící vizi a jeho
  výslovný komentář na pull requestu.

## Zdroje

- PR #229, #257, #376, #385, #807
- [`.claude/rules/instructions.md`](../../.claude/rules/instructions.md)
- [`.claude/hooks/Deny-MetaEdit.ps1`](../../.claude/hooks/Deny-MetaEdit.ps1)
- [`.claude/settings.json`](../../.claude/settings.json)
- [`.claude/agents/reviewer.md`](../../.claude/agents/reviewer.md)
- [`slice-pipeline.js`](../../.claude/skills/product-loop/slice-pipeline.js),
  [`pr-work.js`](../../.claude/skills/product-loop/pr-work.js)
