# ADR-0033: Slice prochází agenty architect, coder a reviewer s připnutými modely; malá změna jde rychlou cestou

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-30
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Pravidla rolí stála v instrukcích session a hlavní vlákno vidělo celou práci. PR #249 je
přesunul do `.claude/agents/` a slice svěřil workflow na pozadí, takže session vidí jen
strukturované výsledky. Architect a reviewer zprvu běželi jen na příznak a všichni agenti na
modelu session (PR #318).

## Rozhodnutí

- Slice vede workflow `slice-pipeline.js`, přepracování komentovaného pull requestu
  `pr-work.js`. Modely a effort připínají definice agentů.
- Architect jen čte a plánuje: opus, xhigh. Plán rozhodne každý soubor, název, signaturu,
  migraci a test.
- Coder implementuje ve vlastním worktree až po pull request: sonnet, medium. Plán plní
  doslova; odchylku uvede v popisu.
- Reviewer kontroluje a opravuje na téže větvi: opus, high (ADR-0034).
- Návrh schválený vlastníkem je plán: architect neběží a coder jede na opus, high.
- Rychlá cesta je coder sám na opus, high, bez plánu a bez reviewera; review z `github.md`
  udělá sám. Nový slice na ni smí jen bez změny chování a bez nového testu; přepracování vždy,
  pokud komentář nežádá refaktoring nebo změnu mimo jmenované soubory.
- Review, bezpečnostní review a screenshoty běží vedle sebe. Uzávěrka zapíše opravy a přepne
  štítek; selhaná fáze předá pull request dalšímu kolu.

## Zvažované alternativy

- **Agenti na modelu session, plán a review jen na příznak.** PR #318 udělal fáze povinné
  a modely připnul. Proč má coder slabší model, zdroje neuvádějí.
- **Plná trojice pro každou změnu.** Rychlá cesta bere změny, které ověří analyzér nebo
  kompilátor (PR #345), a většinu přepracování (PR #524, #666).
- **Review a screenshoty po sobě.** Souběh zkracuje cestu od schválené změny k pull requestu
  připravenému ke kontrole (PR #666).

## Důsledky

- Změna rychlou cestou nemá druhé oči; kritérium ji omezuje (PR #345).
- Reviewer a bezpečnostní reviewer píší na jednu větev; každý před pushem rebasuje (PR #666).
- Práce codera stojí na úplnosti plánu.

## Zdroje

- PR #249, #318, #345, #524, #666
- [`.claude/agents/`](../../.claude/agents)
- [`.claude/rules/agents.md`](../../.claude/rules/agents.md)
- [`slice-pipeline.js`](../../.claude/skills/product-loop/slice-pipeline.js),
  [`pr-work.js`](../../.claude/skills/product-loop/pr-work.js)
- [`product-loop/SKILL.md`](../../.claude/skills/product-loop/SKILL.md)
