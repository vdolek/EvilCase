# EC-0048: Text každé verze souboru je uložený v databázi, má vlastní verze a vzniká na pozadí z fronty v PostgreSQL

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Hledání v obsahu, AI asistent i agenti potřebují text souborů. Číst ho z originálu při každém dotazu
nejde u skenů, které přepisuje placený model, a hledat v něm databáze neumí. Přepis modelem trvá
desítky sekund na stranu a může selhat, takže na něj upload čekat nemůže. Přepis se dá opravit ručně
a oprava se nesmí ztratit.

## Rozhodnutí

- Text má vlastní tabulku: jeden řádek na verzi souboru a na každou její část (přílohu,
  soubor v archivu) se stavem a důvodem, proč text není. Text sám je v druhé tabulce po verzích,
  které jen přibývají; platí verze s nejvyšším číslem.
- Přepis je Markdown v jedné formě, ať ho napsal kód, model, člověk nebo agent. Forma i její kontrola
  jsou na jednom místě v `EvilCase.Domain`. Textový soubor má místo přepisu svůj obsah beze změny.
- Řádek vzniká ve stejné transakci jako verze souboru. Řádky ve stavu Čeká jsou fronta; jiná tabulka
  úloh není.
- Frontu zpracovává služba v procesu aplikace. Řádek bere dotazem `FOR UPDATE SKIP LOCKED`, označí ho
  časem držení a pracuje mimo transakci. Výsledek uloží, jen dokud řádek drží; přerušenou práci po
  vypršení držení vezme znovu.
- Práce běží jako uživatel, který ji spustil, v jeho tenantu.
- Verze se stejným obsahem jako některá starší verze téhož souboru převezme její text.
- Soubory nahrané dřív se samy nezpracují. Chybějící řádek znamená text, který ještě nevznikl.
- Tabulky textu nemají historii a export je nenese.

## Zvažované alternativy

- **Číst text při každém dotazu.** Platilo pro textové formáty, textovou vrstvu PDF a DOCX; nejde
  v něm hledat, opravit ho ani přepsat sken.
- **Text jako soubor vedle originálu.** Databáze by v něm nehledala a zápis by nešel do jedné
  transakce se stavem.
- **Fronta v paměti procesu** jako u ověření podpisů. Restart ji ztratí a přepis modelem je placený.
- **Knihovna pro úlohy na pozadí nebo zprostředkovatel zpráv.** Jeden proces s jednou databází je
  nepotřebuje.
- **Zpětné zpracování starých souborů.** Byl by to kód na jedno použití; text jde vyžádat u souboru.

## Důsledky

- Databáze a její záloha rostou o text dokumentů.
- Text po uploadu chvíli chybí; kdo ho čte, dostane stav.
- Smazání verze souboru smaže i její text včetně ručních oprav.
- Oprava převodu se u hotových textů projeví, až když je někdo nechá vytvořit znovu.

## Zdroje

- Issue #965
- [SDD-012](../sdd/sdd-012-soubory.md), oddíl Uložený text
- [`src/Business/EvilCase.Business/Files/Text/`](../../src/Business/EvilCase.Business/Files/Text/)
- [SELECT … FOR UPDATE SKIP LOCKED](https://www.postgresql.org/docs/current/sql-select.html#SQL-FOR-UPDATE-SHARE)
