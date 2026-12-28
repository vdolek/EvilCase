# ADR-0041: Návrh se schvaluje předem, velká změna jde navazujícími pull requesty a opravy z review patří do původních commitů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** odvozený

## Kontext

Agenti pracují na přímé zadání vlastníka. Tento postup zadával vlastník
postupně; `.claude/rules/` ho nesou ve `workflow.md`, `screens.md` a `github.md`.
Vlastník čte pull request commit po commitu.

## Rozhodnutí

- Větší změna začíná návrhem, který vlastník schválí; schválený návrh je plán. Změna
  vzhledu se nejdřív navrhne na návrhovém plátně mimo repozitář, v desktopové i mobilní velikosti,
  a pull request pak nese snímky výsledku.
- Plánuje jiný model, než implementuje.
- Práce větší než jedno téma nebo moc velká na jedno přečtení končí vždy řadou navazujících pull
  requestů: každý je jedno téma, míří na větev pod sebou a vlastník je dostane všechny najednou
  v pořadí sloučení. CI běží na každé vrstvě (ADR-0024).
- Opravy z review se skládají do původních commitů, aby každý commit dával smysl jako celek.
  Vlastní commit dostane jen oprava, která stojí sama.

Důvod potvrdil vlastník: pull request čte commit po commitu a opravný commit nad chybným commitem
zakrývá, co změna je. Schválený návrh jako plán zkracuje cestu od schválené změny k pull requestu
připravenému ke kontrole (PR #666).

Odvozeno: návrh schválený předem dává vlastníkovi rozhodnout o vzhledu dřív, než vznikne kód.
Navazující pull requesty drží jedno téma na pull request (ADR-0040) a další práce nečeká na
merge. U těchto dvou zdroje důvod neuvádějí.

## Zvažované alternativy

- **Opravné commity nad původními.** Zakrývají, co změna je; důvod je výše.
- **Jeden velký pull request.** Odporuje jednomu tématu na pull request (ADR-0040).
- **Plánovat i schválený návrh.** Plánovalo by se dvakrát (PR #666).
- **Statické návrhy obrazovek v repozitáři.** Odstranil je PR #880 (ADR-0016).

## Důsledky

- Skládání oprav přepisuje historii vlastní větve pull requestu; ta se pak pushuje
  s `--force-with-lease`.
- Každá vrstva navazujících pull requestů stojí jeden běh CI (PR #108).
- Návrh na plátně leží mimo repozitář; repozitář drží jen výsledek a snímky.

## Zdroje

- PR #108, #318, #666, #880
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
- [`.claude/rules/workflow.md`](../../.claude/rules/workflow.md),
  [`.claude/rules/screens.md`](../../.claude/rules/screens.md),
  [`.claude/rules/github.md`](../../.claude/rules/github.md)
