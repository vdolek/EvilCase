# ADR-0011: Bajty souborů leží na disku, bloby se nikdy nemažou a každý upload je verze

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-29
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Úkon nese soubory do 150 MB. Rozhodnout bylo třeba, kde leží jejich bajty, co se s bajty stane po
smazání záznamu a co znamená upload jména, které úkon už má.

## Rozhodnutí

- Bajty leží na souborovém systému pod kořenem z konfigurace; databáze nese jen metadata. Blob se
  jmenuje podle id verze, bez přípony.
- Blob se nikdy fyzicky nemaže. Smazaný soubor nebo verze, neúspěšný upload i upload beze změny
  zanechají osiřelý blob.
- Soubor má číslované verze. Upload jména, které úkon už má, přidá verzi; vrácení starší verze
  uloží její obsah jako novou. Obsah shodný s aktuální verzí verzi nevytvoří.
- SHA-256 verze je kontrolní součet, ne deduplikace.

## Zvažované alternativy

- **Bajty v databázi.** SDD-012 volí souborový systém. Zdroje důvod neuvádějí.
- **Fyzické smazání blobu.** Platilo do PR #496. Důvod potvrdil vlastník: bajty mají přežít
  smazaný záznam stejně jako jeho historie. PR #496 se opírá o historii změn (ADR-0009), která
  drží přeživší blob přiřaditelný.
- **Soubor bez verzí.** Platilo do PR #657. Zdroje důvod neuvádějí.

## Důsledky

- Úložiště jen roste; osiřelý blob nejde vypsat ani uklidit.
- Smazání spisu, úkonu nebo souboru maže jen řádky.
- Více replik potřebuje sdílené úložiště; bez připojeného svazku soubory zaniknou s kontejnerem.
- Odvozeno: záloha musí pokrýt databázi i svazek se soubory; jedno bez druhého nestačí.
- Verze bez blobu odpoví 404 a export ji označí jako chybějící (ADR-0013).

## Zdroje

- PR #331, #496, #657
- [SDD-012](../sdd/sdd-012-soubory.md), oddíly Úložiště, Pravidla, Verze a Rozhodnutí
- [SDD-007](../sdd/sdd-007-domenovy-model.md), oddíl Matice mazání
- [`deploy/README.md`](../../deploy/README.md), oddíly Several replicas a Compose stack
- [`src/Common/EvilCase.Files/`](../../src/Common/EvilCase.Files/)
