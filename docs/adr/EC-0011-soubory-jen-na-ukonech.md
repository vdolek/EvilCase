# EC-0011: Soubor patří právě jednomu úkonu; spis soubory nemá

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-11-28
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Soubory dřív nesl spis i úkon; frontend, API i nástroje MCP proto pracovaly se dvěma druhy
vlastníka souboru. Úkon je jedno podání, rozhodnutí, vyrozumění nebo výzva
([SDD-007](../sdd/sdd-007-domenovy-model.md)).

## Rozhodnutí

- Soubor patří právě jednomu úkonu. Spis vlastní soubory nemá a nese je jen přes své úkony.
- Mezi soubory a jinými entitami nejsou vazby; tentýž dokument ve dvou úkonech jsou dva soubory.
- Výpis, upload a archiv jmenují úkon. Operace nad existujícím souborem bere jen id souboru.
- V úkonu je nejvýše jeden hlavní soubor; spis hlavní soubor nemá.

## Zvažované alternativy

- **Soubory na spisu i na úkonu.** Platilo do PR #765. Důvod potvrdil vlastník: jednodušší
  model, ve kterém soubor leží u podání, ke kterému patří. PR #765 tím ruší abstrakci vlastníka
  souboru ve frontendu a zvláštní routy a nástroje MCP pro soubory spisu.
- **Vazby souboru na více úkonů.** [EC-0001](EC-0001-prvni-pouzitelny-zaklad.md) je vede jako
  non-goal.

## Důsledky

- Migrace smazala záznamy souborů spisů i s verzemi; jejich bloby zůstaly na disku (EC-0010).
- Odvozeno: dokument, který k žádnému úkonu nepatří, potřebuje vlastní úkon.
- Spis ukazuje soubory svých úkonů a podřízených spisů jako strom a stáhne je jedním archivem.
- Detail spisu založí úkon rovnou z vybraných souborů.
- Export spisu soubory nenese; nese je dokument úkonu (EC-0012).

## Zdroje

- PR #765, #766, #768, #771
- [SDD-012](../sdd/sdd-012-soubory.md), oddíly Vlastnictví, Hlavní soubor a Rozhodnutí
- [SDD-005](../sdd/sdd-005-api-konvence.md), oddíly Zdroje a Rozhodnutí
- Dřívější `docs/product/vision.md`, oddíl Doménový model;
  [EC-0001](EC-0001-prvni-pouzitelny-zaklad.md)
