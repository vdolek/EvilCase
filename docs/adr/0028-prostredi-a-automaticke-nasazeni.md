# ADR-0028: Master se nasazuje na staging jako edge, vydání do produkce; nasazení spouští publikace image

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-24
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem

## Kontext

Image se publikuje z masteru a z vydání, jen když projde CI (ADR-0024, ADR-0025). Nová verze
se má nasadit hned, bez čekání na další plánovaný běh aktualizací (PR #881). Samo nasazení
leží mimo tento repozitář.

## Rozhodnutí

- Aplikace běží v prostředí Production, Staging nebo Development; určuje ho
  `ASPNETCORE_ENVIRONMENT` a bez něj platí Production.
- Staging se chová jako Production. Development je jen pro vývoj.
- Image z masteru (`edge`) jde na staging, vydání do produkce.
- Po úspěšné publikaci image spustí workflow tohoto repozitáře nasazení a předá mu `edge`,
  nebo verzi vydání. Jde spustit i ručně, jen z větve `master`
  ([ADR-0068](0068-token-nasazeni-v-prostredi.md)).
- Mimo Production ukazuje aplikace název prostředí v horní liště.
- Staging načítá vzorová data.

Důvod potvrdil vlastník: staging vedle produkce slouží k testování nových funkcí na oddělených
datech, aby se nezasahovalo do produkčních, reálně používaných. Publikace vydání je krok
schválení; nasazení do produkce po ní běží samo. Že se má nová verze nasadit hned, uvádí
PR #881.

## Zvažované alternativy

- **Čekat na plánovaný běh aktualizací.** Nová verze by se nasadila se zpožděním (PR #881).
- **Nepřímý spouštěč z PR #881.** Mohl čerstvý image minout; PR #883 ho nahradil přímým
  spuštěním nasazení.
- **Staging s vlastním chováním.** Odvozeno z účelu stagingu: má ukázat, jak se změna zachová
  v produkci, proto se chová stejně.
- **Zvláštní schválení nasazení do produkce.** Schválením je publikace vydání; důvod je výše.

## Důsledky

- Každý commit na masteru, který projde CI, se dostane na staging bez zásahu člověka.
- Produkci mění jen publikované vydání, nebo ruční spuštění. Vydání publikuje vlastník
  (ADR-0025).
- Workflow potřebuje tajemství s tokenem, který smí nasazení spustit
  ([ADR-0068](0068-token-nasazeni-v-prostredi.md)); bez něj nebo s prošlým tokenem
  se image nenasadí, dokud workflow nespustí někdo ručně.
- Druhý stack na témže hostiteli potřebuje vlastní název projektu, jinak nahradí první.

## Zdroje

- PR #881, #882, #883
- [`deploy/README.md`](../../deploy/README.md), oddíly Tagy v registru a Stack Compose
- [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml)
- [SDD-001](../sdd/sdd-001-architektura.md), oddíl Konfigurace
