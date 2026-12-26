# ADR-0024: Plnou bránou je CI na GitHubu; sestavení bere nálezy analyzátorů a formátu jako chyby

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** doložený

## Kontext

Agenti opakovali bránu CI lokálně: před pushem pouštěli celé sestavení, testy a kontrolu formátu
(PR #260). CI přitom běželo jen na pull requestech do `master`, takže vrstvy pull requestů
postavených na sobě nekontroloval nikdo (PR #108).

## Rozhodnutí

- Plná brána je CI na GitHubu: limity délky AI instrukcí, sestavení, testy a SQL skript migrací.
- CI běží na každém pull requestu bez ohledu na cílovou větev. Image se publikuje jen z commitu,
  který jím prošel.
- Sestavení je Release s varováními jako chybami. Styl kódu a analyzátory se vynucují
  v sestavení: pravidla IDE, Meziantou, Roslynator a vlastní pravidla `EB`.
- Lokálně běží jen jedna kontrola codera před posledním pushem: formát, sestavení a testovací
  třídy změněných souborů. Na běh CI žádný agent nečeká.

## Zvažované alternativy

- **Plná brána lokálně před pull requestem.** Opakovala CI; brána se přesunula do CI (PR #260).
- **CI jen pro pull requesty do `master`.** Čtyři pull requesty nebyly nikdy sestavené (PR #108).
- **StyleCop.Analyzers.** Neudržovaný a neslučitelný s extension members; nahradila ho pravidla
  IDE, Meziantou.Analyzer a vlastní analyzátory (PR #16).
- **Samostatný krok formátu a cache NuGet v CI.** Sestavení selže na týchž nálezech (PR #666);
  cache šetřila jen několik sekund (PR #679).

## Důsledky

- Chyba se pozná až po pushi. Červený běh přidá pull requestu příznak `ci-failed` a řeší ho
  hlavní vlákno (PR #366).
- Nové pravidlo analyzátoru je chyba sestavení pro celý kód najednou.

## Zdroje

- PR #16, #108, #260, #361, #366, #666, #679
- [`CI.yml`](../../.github/workflows/CI.yml), [`Docker.yml`](../../.github/workflows/Docker.yml)
- [`github.md`](../../.claude/rules/github.md), [`coder.md`](../../.claude/agents/coder.md)
- [`Directory.Build.props`](../../src/Directory.Build.props),
  [`.editorconfig`](../../src/.editorconfig), [`global.json`](../../src/global.json) v `src/`
