# ADR-0035: Agent nikdy nemerguje ani neuzavírá konverzace; stav pull requestu nesou štítky

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Pull requesty otevírají agenti a píší pod účtem vlastníka (PR #229). GitHub sám ukáže, že pull
request čeká na schválení nebo má červené CI; neukáže, zda na něm agent ještě pracuje, nebo už
čeká na vlastníka (PR #176).

## Rozhodnutí

- Agent nikdy nemerguje a nikdy neuzavírá konverzaci v review. Obojí dělá vlastník.
- Pull request agenta nese právě jeden stavový štítek: `agent-in-progress` (pracuje agent),
  `agent-done` (čeká na vlastníka), `waiting-for-agent` (čeká na agenta). Nastavení jednoho
  ostatní odebere.
- Session přepne na `agent-in-progress` před prací a na `agent-done`, když skončí.
- `ci-failed` je příznak vedle stavu: červené CI ho přidá, zelené odebere.
- Workflow `pr-state.yml` štítky dorovnává: nový pull request z větve `claude/`, `loop/` nebo
  `review/` dostane `agent-in-progress`, komentář `## Code Review` přepne na `agent-done`,
  vlastníkův komentář nebo červené CI přepnou `agent-done` na `waiting-for-agent`, zavření
  štítky odebere.
- Na odpověď čeká jen komentář vlastníka.

Důvod potvrdil vlastník: merge a uzavření konverzace jsou jeho přijetí změny. Důvod štítků
uvádí PR #176.

## Zvažované alternativy

- **Agent merguje po schválení vlastníkem.** Platilo od PR #143; PR #229 to zrušil.
- **Draft a štítky `in-review` a `blocked`.** Platilo od PR #172 a #176; PR #249 zavedl
  stavové štítky.
- **Štítky jen pro autonomní práci.** Platilo od PR #253; PR #647 je dal každému pull requestu
  agenta. Důvod neuvádí.
- **Poznat komentář agenta podle účtu.** Agent píše z více účtů nebo jen s patičkou, proto
  pravidlo stojí na účtu vlastníka (PR #264).

## Důsledky

- Hotová práce čeká na vlastníka; smyčka mezitím nový slice nezačne (ADR-0037).
- Seznam pull requestů ukazuje, na kom který čeká.
- Workflow pozná zápis agenta podle patičky Claude Code; komentář bez ní čte jako vlastníkův.
- Workflow běží na události `pull_request`: pull request Dependabota a forku přeskočí a pull
  request v konfliktu s `master` běh nedostane; štítek pak nastaví session ručně.

## Zdroje

- PR #143, #172, #176, #229, #249, #250, #253, #264, #333, #647
- [`.claude/rules/github.md`](../../.claude/rules/github.md)
- [`.github/workflows/pr-state.yml`](../../.github/workflows/pr-state.yml)
- [`product-loop/SKILL.md`](../../.claude/skills/product-loop/SKILL.md)
