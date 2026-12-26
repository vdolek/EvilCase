# ADR-0025: Verzi určuje tag vydání; sestavení z masteru je edge

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-25
- **Oblast:** CI, verze a závislosti
- **Důvod:** doložený

## Kontext

Image se publikuje z každého pushe do `master` i z každého vydání (PR #29). Běžící aplikace svou
verzi do PR #884 neukazovala.

## Rozhodnutí

- Verzi určuje tag vydání na GitHubu `vX.Y.Z`. Image vydání nese značky `X.Y.Z`, `X.Y`, `X`
  a `latest`; verze s příponou předběžného vydání (`vX.Y.Z-rc.N`) značku `latest` nedostane.
- Vydání publikuje vlastník, když chce nasadit na produkci; publikace je schválením nasazení
  (ADR-0028).
- Sestavení z `master` nese značky `edge` a `master-<sha>` a verzi
  `<poslední vydání>-edge.<počet commitů od něj>`. Místní sestavení má verzi `0.0.0`.
- `edge` se navíc každý týden sestaví znovu bez cache a vydání cache nečte
  ([ADR-0044](0044-akce-na-commit-a-tydenni-edge.md)).
- Verze, commit, jeho datum a datum sestavení přicházejí do sestavení image jako argumenty.
- `GET /version` je vrací komukoli a aplikace je ukazuje v rozhraní.
- Image nese podepsané potvrzení původu, uložené na GitHubu, ne v registru.

Proč je `/version` dostupné bez přihlášení, zdroje neuvádějí.

## Zvažované alternativy

- **MinVer nebo GitVersion.** Nepoužívají se: verze přichází argumentem sestavení a `.git`
  zůstává mimo kontext sestavení (PR #29).
- **Potvrzení původu v registru.** Registr ho vypíše jako další verzi balíčku vedle image, jednu
  na každý push (PR #31).

## Důsledky

- Verzovaný image vzniká jen publikací release na GitHubu; samotný tag ho nevydá.
- Ověření původu image potřebuje přístup ke GitHubu; ověřit ho jen z registru nejde (PR #31).
- Workflow image stahuje celou historii, aby spočítal commity od posledního vydání.
- `/version` prozradí komukoli verzi a commit nasazené aplikace.

## Zdroje

- PR #29, #31, #884
- [`deploy/README.md`](../../deploy/README.md), oddíl Tagy v registru
- [SDD-001](../sdd/sdd-001-architektura.md), oddíl Verze;
  [SDD-016](../sdd/sdd-016-navigace-a-vzhled.md), oddíl Menu a vzhled
- [`Docker.yml`](../../.github/workflows/Docker.yml), [`Dockerfile`](../../Dockerfile)
