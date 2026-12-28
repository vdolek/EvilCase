# ADR-0024: Vlastní analyzátory a nastavení sestavení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** doložený

## Kontext

CI je plná brána ([SHR-0002](shared/SHR-0002-pull-requesty-review-a-slucovani.md),
[SHR-0007](shared/SHR-0007-ci-a-zavislosti.md)). Toto ADR drží, co do ní patří v tomto repozitáři.

## Rozhodnutí

- Sestavení je Release s varováními jako chybami. Styl kódu a analyzátory se vynucují
  v sestavení: pravidla IDE, Meziantou, Roslynator a vlastní pravidla `EC`.
- Kontrolu null u nenulovatelného parametru hlásí analyzátor `EC0005` jako chybu.
- CI kontroluje také SQL skript migrací.
- Zranitelnost v tranzitivní závislosti, NuGet i npm, se řeší přímým odkazem na opravenou verzi.
- Lokální kontrola změny je formát, sestavení a testovací třídy změněných souborů. Na běh CI žádný
  agent nečeká.
- Testy si PostgreSQL spouštějí samy přes Testcontainers a potřebují Docker.
- Připravený kontejner Claude Code na webu bere verzi .NET SDK z `global.json`.

## Zvažované alternativy

- **StyleCop.Analyzers.** Neudržovaný a neslučitelný s extension members; nahradila ho pravidla
  IDE, Meziantou.Analyzer a vlastní analyzátory (PR #16).
- **Cache NuGet v CI.** Šetřila jen několik sekund (PR #679).

## Důsledky

- Nové pravidlo analyzátoru je chyba sestavení pro celý kód najednou.

## Zdroje

- PR #16, #343, #401, #679, #794
- [`CI.yml`](../../.github/workflows/CI.yml),
  [`session-start.sh`](../../.claude/hooks/session-start.sh)
- [`Directory.Build.props`](../../src/Directory.Build.props),
  [`.editorconfig`](../../src/.editorconfig), [`global.json`](../../src/global.json) v `src/`
