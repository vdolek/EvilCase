# EC-0031: Vize, produktová smyčka a pojmenovaní agenti se ruší; práci zadává vlastník přímo

- **Stav:** Zrušeno
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Produktová smyčka stavěla vizi po jednom slice z issues se štítkem `loop`
([EC-0029](EC-0029-produktova-smycka.md)); slice procházel agenty architect, coder a reviewer
([EC-0027](EC-0027-pipeline-pojmenovanych-agentu.md)). Práci dnes zadává vlastník přímo
v konverzaci a agent ji dělá přes pull requesty
([SHR-0003](../shared/SHR-0003-plan-kresba-a-rada-pull-requestu.md)).

## Rozhodnutí

- Vize (`docs/product/vision.md`) zaniká. Priority a non-goals prvního základu nese
  [EC-0001](../EC-0001-prvni-pouzitelny-zaklad.md), doménové pojmy
  [SDD-007](../../sdd/sdd-007-domenovy-model.md).
- Produktová smyčka zaniká: `.claude/loop.md`, skill product-loop s workflow `slice-pipeline.js`
  a `pr-work.js`, skill bootstrap-backlog, šablona issue slice, štítky `loop`, `blocked`
  a `waiting-for-owner` a povolení plánovače v `.claude/settings.json`.
- Pojmenovaní agenti architect, coder a reviewer v `.claude/agents/` zanikají.
- Povinné code review ([SHR-0002](../shared/SHR-0002-pull-requesty-review-a-slucovani.md)) platí dál; delegaci do
  subagentů ruší [EC-0039](../EC-0039-ai-pracuje-v-hlavnim-checkoutu.md).
- Snímky obrazovek pořizuje `pnpm screenshots` (`src/App/EvilCase.App/screenshots.ts`); postup
  popisuje [docs/visual-proof.md](../../visual-proof.md).
- SDD nejmenují milníky.

Důvod potvrdil vlastník: vize, smyčka ani pojmenovaní agenti se již nepoužívají.

## Zvažované alternativy

- **Ponechat je bez použití.** Instrukce a dokumenty by popisovaly postup, který neplatí.

## Důsledky

- Co se staví, určuje vlastník zadáním; SDD a ADR zapisují, co z toho platí.
- Review dělá session, která pull request otevřela, `/code-review` podle `github.md`.
- EC-0027 a EC-0029 mají stav Zrušeno.

## Zdroje

- [`.claude/rules/github.md`](../../../.claude/rules/github.md)
- [`run-app/SKILL.md`](../../../.claude/skills/run-app/SKILL.md)
- [EC-0001](../EC-0001-prvni-pouzitelny-zaklad.md), [SDD-007](../../sdd/sdd-007-domenovy-model.md)
