# EC-0050: PDF a obrázky přepisuje model po stranách, výchozí je silný; strany pro něj připravuje PdfPig a Magick.NET

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Většina dokumentů ve spisech je PDF a fotka. Textovou vrstvu nemá každé PDF a tabulky, nadpisy ani
razítka z ní poznat nejdou. Chyba v částce nebo ve spisové značce je horší než chybějící text, protože si
jí nikdo nevšimne. Model stojí peníze za každou stranu, může odmítnout, odpověď useknout i nebýt
dostupný.

## Rozhodnutí

- Každou stranu PDF a každý obrázek přepíše model. Textová vrstva se nečte.
- Model dostane jednu stranu, zadání s formou přepisu a žádné nástroje. Úsilí je nízké.
- Strana, která je celá jeden sken, jde jako obrázek. Ostatní strany jdou jako jednostránkové PDF.
  Obrázek, který to potřebuje, se otočí, převede na JPEG nebo PNG a zmenší na 2 576 px delší strany; víc
  model nevidí.
- Obrázky čte a převádí Magick.NET (`Magick.NET-Q8-AnyCPU`), jen ve vyjmenovaných formátech a s limitem
  rozměrů a paměti. Strany PDF vyjímá PdfPig.
- Automatický přepis dělá model zvolený v nastavení, výchozí silný. Kdo si přepis vyžádá, volí silný,
  nebo rychlý.
- PDF nad 50 stran se přepíše jen na vyžádání, nad 500 stran vůbec.
- Hotové strany drží fronta, dokud není hotový celý soubor. Pokus po chybě je neplatí znovu a dlouhé
  soubory se ve frontě střídají.
- Strana, kterou model odmítne nebo nedokončí, má v textu `[stranu se nepodařilo přepsat]`.

Naměřená kvalita (2027-01-02, Claude Opus 5.6 jako silný, Claude Haiku 5.5 jako rychlý):

| Vzorek | Silný model | Rychlý model |
| --- | --- | --- |
| 55 umělých stran: PDF s textem, čistý a šikmý sken, PDF ze skenů, fotka | bez chyby, 3 115 z 3 115 čísel | 0–0,6 % chybných znaků, 3 115 z 3 115 čísel |
| 11 umělých stran jako fax | bez chyby, 623 z 623 čísel | 0,2 % chybných znaků, 607 z 623 čísel |
| 17 skutečných stran s textovou vrstvou, 1 143 čísel | 5 opakovaných čísel vynechal, žádné nezměnil | 24 čísel vynechal, 1 změnil |
| 3 skutečné strany vyplněné rukou | 1 chybná číslice, nejistá místa označil `[nečitelné]` | přes 20 chybných čísel bez označení |
| cena strany | 0,03–0,04 USD | 0,001 USD |

Starší běh silného modelu na faxu našel 618 z 623 čísel; výsledek se mezi běhy liší. Skutečných stran
bylo 45. Přepisy stran bez textové vrstvy se porovnaly navzájem a rozdíly s originálem; chybu, kterou
udělaly oba modely stejně, takové měření neukáže.

## Zvažované alternativy

- **Rychlý model jako výchozí.** Čísla ve faxu a v rukopisu mění a neoznačí to.
- **Textová vrstva tam, kde je.** Je zdarma a přesná, ale ztrácí tabulky a pořadí čtení, a dvě cesty by
  daly dvě různé podoby přepisu.
- **Celé PDF v jednom požadavku.** Chyba uprostřed zahodí všechno a jednu stranu by nešlo přepsat znovu.
- **OCR (Tesseract) jako kontrola modelu.** Ve zkoušce označil za podezřelé i dobře přečtené strany.
- **Vyšší úsilí modelu.** Nečetlo lépe a stálo víc.
- **Jiná knihovna pro obrázky.** Magick.NET čte i HEIC, AVIF, BMP a obrázky uvnitř PDF, běží na Alpine
  Linuxu a má licenci Apache 2.0.

## Důsledky

- Bez zapnutého AI asistenta PDF a obrázky text nemají, dokud ho někdo nedodá.
- Přepis není doslovný originál; u čísel a citací rozhoduje originál.
- Obsah dokumentů odchází k poskytovateli modelu.
- Image aplikace nese nativní knihovnu ImageMagick; bezpečnostní opravy chodí jako nová verze balíčku.
- Změna modelu nebo zadání potřebuje nové měření (EC-0049).

## Zdroje

- Issue #965
- [SDD-012](../sdd/sdd-012-soubory.md), oddíl Přepis modelem; [SDD-024](../sdd/sdd-024-ai-asistent.md)
- [`src/Business/EvilCase.Business/Files/Text/`](../../src/Business/EvilCase.Business/Files/Text/)
- [Vision](https://platform.claude.com/docs/en/build-with-claude/vision),
  [PDF support](https://platform.claude.com/docs/en/build-with-claude/pdf-support)
- [Magick.NET](https://github.com/dlemstra/Magick.NET)
