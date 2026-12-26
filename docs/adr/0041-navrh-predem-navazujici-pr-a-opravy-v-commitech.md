# ADR-0041: Návrh se schvaluje předem, velká změna jde navazujícími pull requesty a opravy z review patří do původních commitů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** odvozený

## Kontext

Mimo produktovou smyčku pracují agenti na přímé zadání vlastníka. Tento postup zadával vlastník
postupně; `.claude/rules/` z něj nesou jen část: návrh schválený vlastníkem je plán (`agents.md`).
Vlastník čte pull request commit po commitu.

## Rozhodnutí

- Větší změna začíná návrhem, který vlastník schválí; schválený návrh je plán (ADR-0033). Změna
  vzhledu se nejdřív navrhne na návrhovém plátně mimo repozitář a pull request pak nese snímky
  před změnou a po ní.
- Plánuje a implementuje jiný model: architect na opus a xhigh, coder na sonnet a medium; se
  schváleným návrhem běží coder na opus a high (ADR-0033).
- Práce větší než jedno téma jde řadou navazujících pull requestů: každý je jedno téma a míří
  na větev pod sebou. CI běží na každé vrstvě (ADR-0024).
- Opravy z review se skládají do původních commitů, aby každý commit dával smysl jako celek.
  Vlastní commit dostane jen oprava, která stojí sama.

Důvod potvrdil vlastník: pull request čte commit po commitu a opravný commit nad chybným commitem
zakrývá, co změna je. Schválený návrh jako plán zkracuje cestu od schválené změny k pull requestu
připravenému ke kontrole (PR #666).

Odvozeno: návrh schválený předem dává vlastníkovi rozhodnout o vzhledu dřív, než vznikne kód.
Navazující pull requesty drží jedno téma na pull request (ADR-0040) a další práce nečeká na
merge. Plán rozhoduje každý soubor, název a test, takže jeho implementace nepotřebuje nejsilnější
model. U těchto tří zdroje důvod neuvádějí.

## Zvažované alternativy

- **Opravné commity nad původními.** Zakrývají, co změna je; důvod je výše.
- **Jeden velký pull request.** Odporuje jednomu tématu na pull request (ADR-0040).
- **Architect plánuje i schválený návrh.** Plánovalo by se dvakrát (PR #666).
- **Statické návrhy obrazovek v repozitáři.** Odstranil je PR #880 (ADR-0016).

## Důsledky

- Skládání oprav přepisuje historii vlastní větve pull requestu; ta se pak pushuje
  s `--force-with-lease`.
- Každá vrstva navazujících pull requestů stojí jeden běh CI (PR #108).
- Z tohoto postupu nesou `.claude/rules/` jen schválený návrh jako plán; zbytek platí tímto ADR.
- Návrh na plátně leží mimo repozitář; repozitář drží jen výsledek a snímky.

## Zdroje

- PR #108, #318, #666, #880
- [`.claude/rules/agents.md`](../../.claude/rules/agents.md),
  [`.claude/rules/github.md`](../../.claude/rules/github.md)
- [`.claude/agents/`](../../.claude/agents)
