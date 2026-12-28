# ADR-0026: Závislosti aktualizuje Dependabot týdně: minor a patch ve skupině, major zvlášť

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-14
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Repozitář má pět zdrojů závislostí: balíčky NuGet, .NET SDK, balíčky npm frontendu, akce
GitHub Actions a základní image v `Dockerfile`. Dřív měly skupinu jen těsně svázané balíčky NuGet (PR #805).

## Rozhodnutí

- Dependabot kontroluje všech pět zdrojů jednou týdně, s odkladem sedm dní od vydání.
  Odklad nemají bezpečnostní aktualizace (PR #805) a základní image
  ([ADR-0069](0069-pripnute-zakladni-image.md)).
- Aktualizace minor a patch jdou za každý ze zdrojů NuGet, npm, akce a základní image v jednom pull requestu.
  Major jde zvlášť; u NuGet spolu jen těsně svázané balíčky.
- Verze NuGet drží `Directory.Packages.props`, verze npm jsou přesné, SDK připíná `global.json`.
- Základní image jsou připnuté na tag a digest ([ADR-0069](0069-pripnute-zakladni-image.md)).
- Akce v CI jsou připnuté na commit ([ADR-0044](0044-akce-na-commit-a-tydenni-edge.md)).
- Kdo rozhoduje o jiné změně závislosti, určuje
  [ADR-0043](0043-bezna-zavislost-a-pomocna-metoda.md).

Důvod potvrdil vlastník: skupiny drží počet pull requestů nízký a změny major, které mohou být
nekompatibilní, se posuzují jednotlivě. Proč má aktualizace odklad, zdroje neuvádějí.

## Zvažované alternativy

- **Pull request na každou aktualizaci mimo svázané balíčky.** Stav před PR #805; důvod změny
  je výše.

## Důsledky

- Běžná aktualizace mimo základní image dorazí nejdřív sedm dní po vydání (PR #805).
- Zranitelnost v tranzitivní závislosti se řeší přímým odkazem na opravenou verzi (PR #794).
- Opravu runtime přinese až sloučený pull request, který posune základní image
  ([ADR-0069](0069-pripnute-zakladni-image.md)).

## Zdroje

- PR #794, #805, #849
- [`dependabot.yml`](../../.github/dependabot.yml),
  [`.claude/rules/code.md`](../../.claude/rules/code.md)
- [`Directory.Packages.props`](../../src/Directory.Packages.props),
  [`global.json`](../../src/global.json), [`package.json`](../../src/App/EvilCase.App/package.json)
