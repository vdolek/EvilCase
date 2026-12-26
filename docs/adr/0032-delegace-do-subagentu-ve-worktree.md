# ADR-0032: Hlavní vlákno orchestruje; každou změnu repozitáře dělá subagent ve vlastním worktree

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-07
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Kolo smyčky spuštěné přímo v session plnilo její kontext výpisy sestavení, diffy a odpověďmi
API; po zhuštění kontextu chyběl detail, který potřebovalo další kolo (PR #130). Subagenti
sdíleli jeden checkout a `git checkout` v jednom zničil, co držel druhý (PR #131). Souběžné
běhy aplikace se srážely o port 5000 a jednu databázi (PR #187).

## Rozhodnutí

- Hlavní vlákno každou změnu repozitáře deleguje; samo orchestruje a drží výsledky. Výjimka
  pro malé úpravy neplatí.
- Subagent, který do repozitáře píše, dostane `isolation: "worktree"`, vlastní kopii `.env`,
  vlastní port a databázi; ty mu dá `Start-EvilCase.ps1` ze skillu run-app.
- Hlavní checkout nikdy nedrží delegovanou větev, ani přes `--ignore-other-worktrees`.
- Pracovní soubory patří do scratchpadu session.
- V Claude Code na webu připraví `session-start.sh` SDK, Docker, PostgreSQL, `.env`
  a certifikát; `.env` vznikne jen v hlavním checkoutu a worktree si ho kopíruje.
- Otázku subagent vrací, neptá se sám (ADR-0036).

## Zvažované alternativy

- **Práce přímo v hlavním vlákně.** Plní kontext session a zhuštění ztrácí detail (PR #130).
- **Delegovat jen kolo smyčky.** Stejný důvod platí pro každou práci v repozitáři (PR #131).
- **Výjimka pro malé úpravy.** Platila od PR #131; PR #267 ji zrušil a důvod neuvádí.
- **Sdílený checkout.** `git checkout` jednoho subagenta tiše zničí práci druhého (PR #131).
- **Pevný port a jedna databáze.** Souběžní agenti se o ně sráželi (PR #187).

## Důsledky

- Session drží jen výsledky a vydrží déle bez zhuštění kontextu.
- Subagent začíná bez kontextu; co má přežít, patří do repozitáře nebo na GitHub (PR #130).
- Každý souběžný běh stojí vlastní sestavení, port a databázi.
- Dvě úlohy nad týmž souborem nejsou nezávislé a nejdou ven současně (PR #131).

## Zdroje

- PR #93, #130, #131, #187, #267, #472
- [`.claude/rules/agents.md`](../../.claude/rules/agents.md)
- [`.claude/skills/run-app/SKILL.md`](../../.claude/skills/run-app/SKILL.md)
- [`.claude/hooks/session-start.sh`](../../.claude/hooks/session-start.sh)
