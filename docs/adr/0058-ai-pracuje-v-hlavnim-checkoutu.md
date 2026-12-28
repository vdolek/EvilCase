# ADR-0058: AI pracuje v hlavním checkoutu jako každá jiná session; delegace ani worktree nejsou povinné

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

[ADR-0032](0032-delegace-do-subagentu-ve-worktree.md) ukládal delegovat každou změnu repozitáře
subagentovi ve vlastním worktree.

## Rozhodnutí

- Session smí repozitář měnit sama v hlavním checkoutu. Subagenti ani worktree povinní nejsou.
- Plánuje dál jiný model, než implementuje
  ([ADR-0041](0041-navrh-predem-navazujici-pr-a-opravy-v-commitech.md)), a pull request dál projde
  code review i security review ([ADR-0034](0034-code-review-pred-predanim.md)).
- `Start-EvilCase.ps1` ze skillu run-app dává každému běhu vlastní port a databázi, takže mohou běžet
  dva najednou.

## Zvažované alternativy

- **Povinná delegace do subagentů ve worktree.** Platila podle ADR-0032; vlastník ji zrušil.

## Důsledky

- Souběžná práce ve sdíleném checkoutu si může přepsat soubory; kdo ji pouští, odděluje ji sám.

## Zdroje

- [`.claude/skills/run-app/SKILL.md`](../../.claude/skills/run-app/SKILL.md)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
