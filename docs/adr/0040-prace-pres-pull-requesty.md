# ADR-0040: Každá změna jde přes pull request z větve: jedno téma, commit po logických celcích

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-04
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** doložený

## Kontext

Změny píší převážně AI agenti a schvaluje je vlastník. Pravidla chování platila jen pro produktovou
smyčku, takže běžná session otevřela pull request o 32 souborech (PR #147). Tvar popisů držela
pravidla (PR #252) a snímky obrazovek se vkládaly pokaždé jinak (PR #435).

## Rozhodnutí

- Do `master` se nikdy nepushuje. Práce jde pull requestem z větve.
- Pull request je jedno téma a otevírá se připravený k review. Titulek a popis odpovídají diffu.
- Každý logický celek, který stojí sám, je vlastní commit a pushuje se hned.
- Změna chování v kategorii, kterou jmenují pravidla testů, nese test. Dokumentace se mění v commitu
  kódu.
- Popis vyplňuje šablonu pull requestu nebo šablonu issue: chyba, nebo nová funkce.
- Pull request, který mění obrazovku, nese snímky v desktopové i mobilní velikosti. Leží na osiřelé větvi `docs/images`, ne v diffu.
- Merguje a konverzace review uzavírá jen vlastník
  ([ADR-0035](0035-agent-nemerguje-stav-nesou-stitky.md)); `CODEOWNERS` mu přiřazuje celý repozitář.

## Zvažované alternativy

- **Pravidla chování jen ve smyčce.** Platilo do PR #147; běžnou session nevázala.
- **Jeden commit na konci práce.** Praxe do PR #36. Zdroje důvod neuvádějí.
- **Tvar popisů psaný v pravidlech.** PR #252 ho přenesl do šablon, aby agent i webové rozhraní
  vycházely z téhož.
- **Snímky jen v desktopové šířce.** Platilo do 2026-12-26; mobil se přidával jen u responzivní
  změny.
- **Snímky ve větvi změny.** PR #192 je přesunul na osiřelou větev; do diffu změny nevstupují.

## Důsledky

- Vlastník reviduje po jednom tématu; práce na více tématech se dělí do více pull requestů.
- Rozpracovaná práce je na větvi vidět po celcích, protože každý commit se hned pushuje.
- Snímky a popisy jsou veřejné, takže nesou jen syntetická data
  ([ADR-0002](0002-verejny-repozitar-bez-licence-a-realnych-dat.md)).

## Zdroje

- PR #36, #147, #192, #252, #435
- [`.claude/rules/github.md`](../../.claude/rules/github.md),
  [docs/visual-proof.md](../visual-proof.md), [CODEOWNERS](../../.github/CODEOWNERS)
- [`pull_request_template.md`](../../.github/pull_request_template.md),
  [`ISSUE_TEMPLATE`](../../.github/ISSUE_TEMPLATE)
