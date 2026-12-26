# ADR-0001: První cíl je použitelný základ: jeden uživatel vede reálný spis ručně

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-04
- **Oblast:** Produkt a rozsah
- **Důvod:** doložený

## Kontext

První vize (PR #37) počítala i s lhůtami, časovou osou a importem složek z disku. Aplikace přitom
ještě nenahradila složku na disku, ve které se spis vede. Vize řadí priority podle toho, co při
práci s reálným spisem bolí nejvíc.

## Rozhodnutí

Současný cíl je první použitelný základ: jeden člověk vede reálný spis ručně a každý spis, úkon,
dokument, kontakt i poznámka žije v aplikaci místo ve složce na disku.

- Horizont je jeden tenant s jedním uživatelem a ruční zadávání.
- Vše, co uživatel zadá, jde editovat i smazat.
- Co základ vynechává, jmenuje vize jako non-goals. Model tomu nechává místo, nic se nestaví.
- Základ je hotový, když jde reálný spis vést ručně od začátku do konce.

## Zvažované alternativy

- **Široká první vize.** PR #145 ji po rozhodnutí s vlastníkem zúžil na základ a lhůty, časovou osu
  i import přesunul do non-goals. Vize říká, že základ je záměrně malý a zbytek přijde po krocích.
- **Tenance mimo rozsah.** PR #145 ji řadil mezi non-goals; PR #270 ji vrátil jako vynucený model
  ([ADR-0008](0008-vynucena-tenance.md)).

## Důsledky

- Každá obrazovka se staví a ověřuje nad rozsahem reálného případu; vzorová data jsou jeho
  pseudonymizovaný přepis.
- Rozšíření nad základ přibývá po krocích a nese ho vlastní SDD.
- Seznam non-goals mění jen vlastník; rozšíření nad základ se s ním musí shodovat.
- Role, registrace a více uživatelů v tenantu aplikace nemá.

## Zdroje

- PR #37, #145, #270
- [Vize](../product/vision.md), oddíly Horizont, Priority, Milníky a Non-goals pro teď
