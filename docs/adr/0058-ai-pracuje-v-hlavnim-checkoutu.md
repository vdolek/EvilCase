# ADR-0058: AI pracuje v hlavním checkoutu a ptá se vlastníka v konverzaci; delegace ani worktree nejsou povinné

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

AI mění repozitář samostatně a při práci naráží na místa, která issue ani SDD nerozhodují.

## Rozhodnutí

- Session smí repozitář měnit sama v hlavním checkoutu. Subagenti ani worktree povinní nejsou.
- Plánuje dál jiný model, než implementuje
  ([SHR-0003](shared/SHR-0003-plan-kresba-a-rada-pull-requestu.md)), a pull request dál projde code
  review i security review ([SHR-0002](shared/SHR-0002-pull-requesty-review-a-slucovani.md)).
- `Start-EvilCase.ps1` ze skillu run-app dává každému běhu vlastní port a databázi, takže mohou běžet
  dva najednou.
- Cokoli nejasného je otázka vlastníkovi v konverzaci, nikdy GitHub issue. Každá otázka je
  vlastní zpráva s `PushNotification`.
- Úkol, kterého se otázka týká, čeká na odpověď; ostatní práce pokračuje.
- Odpověď je vlastníkova zpráva v konverzaci nebo jeho komentář na položce.
- AI se ptá na to, co je nejasné, ne o svolení.

## Zvažované alternativy

- **Povinná delegace do subagentů ve worktree:** měla šetřit kontext session a bránit srážkám
  agentů v jednom checkoutu; vlastník ji zrušil.
- **Pojmenovaní agenti architect, coder a reviewer s pevnými modely:** přestali se používat.
- **Produktová smyčka, která sama brala úkoly z issues:** přestala se používat; práci zadává
  vlastník.
- **Otázka jako GitHub issue:** k vlastníkovi se spolehlivě nedostala a práce pokračovala bez
  odpovědi.

## Důsledky

- Souběžná práce ve sdíleném checkoutu si může přepsat soubory; kdo ji pouští, odděluje ji sám.
- Otázka blokuje jen svůj úkol. Bez odpovědi vlastníka úkol stojí.

## Zdroje

- [`.claude/skills/run-app/SKILL.md`](../../.claude/skills/run-app/SKILL.md)
- [`CLAUDE.md`](../../CLAUDE.md), [`.claude/rules/instructions.md`](../../.claude/rules/instructions.md)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
