# ADR-0034: Pull request měnící chování jde vlastníkovi až po jednom code review s opravenými nálezy

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-21
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód píší agenti a přijímá ho jen vlastník (ADR-0035). Dřívější proces měl pět kol review
(PR #229). Review patřilo k pipeline slice; PR #626 ho dal do `github.md`, které načítá každá
session, takže platí i mimo slice.

## Rozhodnutí

- Pull request, který mění chování, jde vlastníkovi až po review `/code-review high`,
  u přepracování `/code-review medium` nad jeho diffem.
  Kde se mění autentizace, izolace tenantů, úložiště souborů, workflow, skript, hook, image,
  nasazení nebo tajemství, přibývá `/security-review`; řada pull requestů ho má jednou, nad celou
  řadou.
- Nálezy se opraví napřed, v témže běhu a na téže větvi. Review je jedno; druhé kolo není.
- Výsledek zapíše komentář podle `.github/code_review_template.md`: co review změnilo, nebo
  že nic.
- Kontrolní seznam jsou `.claude/rules/`. Review hlídá správnost, SDD, testy podle
  `tests.md` (chybějící i nadbytečné), vrstvy, osobní údaje a shodu názvu a popisu s diffem.
  Červená kontrola je nález.
- Review uplatňuje pravidla tak, jak je pull request zanechá. Vlastníkovy komentáře a změny,
  které na ně odpovídají, nálezem nejsou.

Důvod potvrdil vlastník: má dostat změnu s už opravenými nálezy a jedno kolo s opravou na místě
proces zkracuje.

## Zvažované alternativy

- **Pět kol review.** PR #229 je nahradil jedním, v němž reviewer nálezy sám opraví.
- **Review jen na příznak.** Platilo od PR #249; PR #318 ho udělal povinným.
- **Review agentem reviewer ve slice.** Platilo od PR #249; zrušil ho
  [ADR-0042](0042-zruseni-vize-smycky-a-agentu.md).
- **Review podle pravidel na masteru.** Změnu pravidla žádanou vlastníkem pak reviewer četl
  jako porušení a vrátil ji (PR #374).

## Důsledky

- Komentář `## Code review` přepne pull request na `agent-done` (ADR-0035).
- Druhé kolo není: co review nenajde, zůstává na vlastníkovi.

## Zdroje

- PR #229, #249, #318, #374, #626, #666
- [`.claude/rules/github.md`](../../.claude/rules/github.md)
- [`.github/code_review_template.md`](../../.github/code_review_template.md)
