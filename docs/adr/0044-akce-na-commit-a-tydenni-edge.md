# ADR-0044: Akce v CI jsou připnuté na commit, `edge` se týdně sestaví znovu a vydání nečte sdílenou cache

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Workflow mají přístup k tokenům a publikují image. Na commit byla připnutá jen akce třetí strany
(PR #849). Oprava základního image se do `edge` dostala až se změnou v `master` a vrstvu
s nainstalovanými balíčky mohla dál držet cache.

## Rozhodnutí

- Každá akce ve workflow je připnutá na commit, s verzí v komentáři. Novou verzi přináší
  Dependabot (ADR-0026).
- Právo publikovat image má jen job, který ho publikuje. Token po checkoutu nezůstává.
- `edge` se v pondělí v 03:17 UTC sestaví z `master` bez cache. Základní image určuje digest
  v `Dockerfile` ([ADR-0069](0069-pripnute-zakladni-image.md)).
- Plán drží vlastní workflow `weekly-edge.yml`, které volá `Docker.yml`.
- Vydání sdílenou cache nečte ani do ní nezapisuje.
- Sestavení z jedné větve čekají ve frontě, takže se žádné neztratí a starší commit
  nepřepíše novější `edge`.
- Připravený kontejner Claude Code na webu bere verzi .NET SDK z `global.json`.

## Zvažované alternativy

- **Oficiální akce na tagu verze.** Platilo do tohoto rozhodnutí. Odvozeno: tag může
  vydavatel přesunout.
- **Vydání se sdílenou cache.** Platilo do tohoto rozhodnutí. Do cache může zapsat kterékoli
  workflow repozitáře.
- **Plán přímo v `Docker.yml`.** GitHub vypne workflow s plánem po 60 dnech bez aktivity
  v repozitáři; s ním by přestala vycházet i vydání.
- **Týdenní sestavení i pro `latest`.** Neplatí: produkci mění jen vydání (ADR-0028).

## Důsledky

- Týdenní sestavení opraví jen staging, a to balíčky z `apk add`; základní image nemění
  ([ADR-0069](0069-pripnute-zakladni-image.md)). Produkce opravy dostane s dalším vydáním.
  Když na stagingu běží vydání ze stejného commitu, týdenní `edge` ho nenahradí.
- Po 60 dnech bez aktivity se týdenní sestavení zastaví, dokud ho někdo znovu nezapne.
- Sestavení vydání trvá déle.
- Nový job si o potřebná oprávnění musí říct sám.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
- [`CI.yml`](../../.github/workflows/CI.yml), [`Docker.yml`](../../.github/workflows/Docker.yml),
  [`weekly-edge.yml`](../../.github/workflows/weekly-edge.yml),
  [`dependabot.yml`](../../.github/dependabot.yml)
- [`session-start.sh`](../../.claude/hooks/session-start.sh)
- [`deploy/README.md`](../../deploy/README.md), oddíl Tagy v registru
