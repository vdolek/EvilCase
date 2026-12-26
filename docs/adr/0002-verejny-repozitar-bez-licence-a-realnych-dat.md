# ADR-0002: Repozitář je veřejný ke čtení, bez licence k užití a bez reálných dat

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-01
- **Oblast:** Produkt a rozsah
- **Důvod:** doložený

## Kontext

Repozitář i image aplikace jsou veřejně dostupné. Původní licence povolovala osobní nekomerční
užití, takže na veřejném repozitáři dávala licenci každému čtenáři (PR #33). Aplikace vzniká
nad reálnými spisy; ty jmenují úřední osoby a advokáta, kteří k ničemu nedali souhlas (PR #80).

## Rozhodnutí

- Repozitář je veřejný jen ke čtení. `LICENSE.txt` neuděluje žádné právo k užití: spuštění,
  kopírování, úpravy, šíření ani trénování modelů. Svolení je předchozí, písemné a odvolatelné.
- Veřejná dostupnost není svolení. Licenci nese README, metadata sestavení i image.
- Držitelem práv je vlastník.
- V repozitáři ani v žádném zápisu na GitHub není reálný obsah spisů, jména, značky ani osobní
  údaje. Reálné složky spisů jsou jen podklad ke čtení.
- Testovací a vzorová data jsou syntetická nebo pseudonymizovaná; pseudonymizace drží strukturu
  reálného spisu.

## Zvažované alternativy

- **Licence s osobním nekomerčním užitím.** Platila do PR #33. Odporovala si a užití dávala každému,
  kdo repozitář čte.
- **Soukromý repozitář.** PR #33 ho jmenuje jako účinnější krok a nechává ho na samostatné
  rozhodnutí. Důvod potvrdil vlastník: repozitář neobsahuje nic tajného a jeho historie má být
  na GitHubu veřejná.
- **Právnická osoba jako držitel práv.** PR #33 to nechal otevřené; zatím zůstává vlastník.
- **Reálný spis jako testovací data.** Vylučují ho údaje třetích osob ve spisu (PR #80).

## Důsledky

- Příklady v dokumentaci, testech, snímcích obrazovek i pull requestech jsou syntetické.
- Kdo chce software užít, žádá předem.
- Reálný údaj je veřejný okamžikem zápisu; každý text a snímek se kontroluje před ním.

## Zdroje

- PR #33, #80
- [LICENSE.txt](../../LICENSE.txt), [README.md](../../README.md),
  [test-data/README.md](../../test-data/README.md)
- [`.claude/rules/github.md`](../../.claude/rules/github.md)
- [Vize](../product/vision.md), oddíl Soukromí
