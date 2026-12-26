# Případ 01 — překročení rychlosti, odpovědnost provozovatele

Jeden reálný spis, pseudonymizovaný (viz `README.md`). Vede od automatizovaného měření rychlosti
přes pokutu v prvním stupni a odvolání až k správní žalobě, která u soudu dosud běží. Visí na něm
sedm souběžných linií podřízených spisů, většinou žádostí o informace, které sbíraly důkazy pro hlavní
linii.

**Kořenová složka** `2025-05-28 - Speeding Vzorov - 121 in 110`
**Stav** `Active` · **Štítky** `speeding`, `operator-liability`, `information-request`

## Účastníci

| Klíč | Druh | Jméno | Role v tomto spisu |
| --- | --- | --- | --- |
| `subject` | Osoba | Ing. Petr Vzorek | provozovatel vozidla; odvolatel, žalobce |
| `first-instance` | Úřad | Městský úřad Vzorov, odbor vnitřních věcí | vydal příkaz a rozhodnutí |
| `appellate` | Úřad | Krajský úřad Vzorového kraje | rozhodl o odvolání; žalovaný ve správní žalobě |
| `court` | Úřad | Krajský soud ve Vzorově | projednává správní žalobu |
| `police` | Úřad | Policie Vzorového kraje | provozovala měření |
| `ministry-transport` | Úřad | Ministerstvo dopravy | odpovědělo na žádost o informace |
| `ministry-interior` | Úřad | Ministerstvo vnitra | nárok na nemajetkovou újmu, podnět k přezkumu |
| `roads` | Úřad | Ředitelství silnic a dálnic | odpovědělo na žádost o informace |
| `bar` | Úřad | Česká advokátní komora | přijala kárný podnět |
| `mayor` | Úřední osoba | starosta Městského úřadu Vzorov | odvolal se proti rozhodnutí o svém přestupku |
| `officer` | Úřední osoba | pověřená úřední osoba | vyřizovala žádosti o informace |

## Spisové značky a čísla jednací

| Označení | Přidělil | Co označuje |
| --- | --- | --- |
| `VV41/2025/08464` | `first-instance` | správní řízení (interně) |
| `MUVZ/2025/80535` | `first-instance` | příkaz |
| `MUVZ/2025/82743` | `first-instance` | vyrozumění o pokračování řízení |
| `MUVZ/2025/93547` | `first-instance` | rozhodnutí prvního stupně |
| `KUVZ 109838/2025` | `appellate` | rozhodnutí o odvolání |
| `10 A 1/2025` | `court` | správní žaloba |

## Úkony

Směr je z pohledu účastníka: **odchozí** podává on, **příchozí** dostává. *Zařazeno podle* říká, zda
druh úkonu vzešel z přečteného dokumentu, nebo jen z jeho názvu.

| # | Směr | Úkon | Datum | Označení | Soubory | Zařazeno podle |
| --- | --- | --- | --- | --- | --- | --- |
| 01 | příchozí | Výzva k zaplacení určené částky (odpovědnost provozovatele) | — | — | pdf | názvu |
| 02 | příchozí | Příkaz ukládající pokutu | 2025-07-31 | `MUVZ/2025/80535` | pdf | obsahu úkonu 03 |
| 03 | odchozí | Odpor proti příkazu, který ho celý ruší | 2025-08-04 | `VV41/2025/08464` | docx + pdf | obsahu |
| 04 | příchozí | Vyrozumění o pokračování řízení a výzva k vyjádření k podkladům | 2025-08-06 | `MUVZ/2025/82743` | pdf | obsahu úkonu 05 |
| 05 | odchozí | Vyjádření k podkladům před vydáním rozhodnutí | 2025-08-18 | `VV41/2025/08464` | docx + pdf | obsahu |
| 06 | příchozí | Rozhodnutí prvního stupně: vinen, pokuta 2 000 Kč, náklady 2 500 Kč | 2025-09-02 | `MUVZ/2025/93547` | pdf | obsahu úkonu 07 |
| 07 | odchozí | Odvolání proti rozhodnutí v plném rozsahu | 2025-09 | `MUVZ/2025/93547` | docx + pdf | obsahu |
| 08 | příchozí | Rozhodnutí o odvolání | 2025-09-26 | `KUVZ 109838/2025` | pdf | obsahu úkonu 09 |
| 09 | odchozí | Správní žaloba s návrhem na přiznání odkladného účinku | 2025-10 | `10 A 1/2025` | docx + pdf | obsahu |
| 10 | příchozí | Poučení o možné podjatosti senátu | — | `10 A 1/2025` | pdf | názvu |
| 11 | příchozí | Výzva k zaplacení soudního poplatku | 2025-10-09 | `10 A 1/2025-31` | pdf | obsahu úkonu 16 |
| 12 | odchozí | Odpověď na poučení, souhlas s rozhodnutím bez jednání, vyčíslení nákladů | 2025-10-07 | `10 A 1/2025` | docx + pdf | obsahu |
| 13 | odchozí | Doplnění žaloby: materiální stránka přestupku | — | `10 A 1/2025` | docx + pdf | obsahu |
| 13 | odchozí | Doplnění žaloby: nezákonnost měření rychlosti | — | `10 A 1/2025` | docx + pdf | obsahu |
| 14 | příchozí | Nepřiznání odkladného účinku | — | `10 A 1/2025` | pdf | názvu |
| 15 | příchozí | Přípis soudu | — | `10 A 1/2025` | pdf | názvu |
| 15 | příchozí | Vyjádření žalovaného | — | `10 A 1/2025` | pdf | názvu |
| 16 | odchozí | Vyčíslení nákladů řízení | 2025-10-18 | `10 A 1/2025` | docx + pdf | obsahu |
| 17 | odchozí | Doplnění žaloby: rozpor mezi rozhodnutími, replika k vyjádření žalovaného | — | `10 A 1/2025` | docx + pdf | obsahu |
| 18 | odchozí | Žádost o prodloužení lhůty k doplnění žaloby | — | `10 A 1/2025` | docx + pdf | obsahu |
| 19 | odchozí | Druhá žádost o prodloužení lhůty | 2025-11-25 | `10 A 1/2025` | docx + pdf | obsahu |
| 20 | odchozí | Třetí žádost o prodloužení lhůty | 2026-12-30 *(jak stojí v dokumentu)* | `10 A 1/2025` | docx + pdf | obsahu |
| 21 | odchozí | Závěrečné doplnění žaloby | 2026-03-13 | `10 A 1/2025` | docx + pdf, + `21a` balík důkazů (zip) | obsahu |

## Podřízené spisy

Devět z nich jsou žádosti o informace podané kvůli důkazům pro hlavní linii; ostatní jsou samostatná
řízení, která z ní odbočují. Uzavřené jsou tak označené v názvu složky.

| Pořadí | Podřízený spis | Uzavřený | Úkony | Proti |
| --- | --- | --- | --- | --- |
| 01 | Žádost o informace — Ministerstvo dopravy | ano | 4 (+7 příloh včetně smlouvy a situačního plánu) | `ministry-transport` |
| 01 | Žádost o informace — Policie | ano | 6 | `police` |
| 01 | Žádost o informace — Vzorov 1 | ano | 2 | `first-instance` |
| 01 | Žádost o informace — Vzorov 2, soupis spisu | ano | 5 | `first-instance` |
| 01 | Žádost o informace — Vzorov 3 | ano | 17, včetně stížnosti na nečinnost a dvou opatření proti nečinnosti | `first-instance`, `appellate` |
| 01 | Žádost o informace — Vzorov 4, dopis | ano | 4 | `first-instance` |
| 01 | Žádost o informace — Vzorov 4, dopis (krajský úřad) | ano | 2 | `appellate` |
| 01 | Žádost o informace — Vzorov 5, pokyny pověřené úřední osobě | ano | 2 | `first-instance` |
| 01 | Žádost o informace — silniční úřad | ano | 2 | `roads` |
| 02 | Předžalobní výzva | ne | 2 (+2 přílohy) | `first-instance` |
| 03 | Otevřený dopis zastupitelstvu | ne | 1 (+3 přílohy) | `first-instance` |
| 04 | Nemajetková újma — Ministerstvo vnitra | ne | 4 (+4 přílohy) a vlastní vnořená žádost o informace | `ministry-interior` |
| 05 | Oznámení přestupku starosty | ne | 18, včetně starostova odvolání a podnětu k přezkumu | `first-instance`, `ministry-interior` |
| 06 | Kárný podnět advokátní komoře | ne | 4 (+7 příloh) | `bar` |
| 07 | Pojistná událost z pojištění právní ochrany | ne | 1 (+9 příloh) | pojišťovna |

## Co tento spis říká o modelu

Zapsáno proto, že kvůli tomu cvičení vzniklo. Každý bod je skutečná vlastnost skutečného spisu, kterou
model v dnešní podobě nedrží.

1. **Dva úkony mohou sdílet jedno pořadové číslo.** Čísla 13 a 15 pokrývají každé dva nesouvisející
   dokumenty: dvě samostatná doplnění žaloby a přípis soudu vedle vyjádření žalovaného. Pořadové číslo
   není klíč.
2. **Pořadová čísla mají i podřízené spisy a opakují se.** Devět podřízených spisů má `01`. Číslo
   seskupuje *linii* souvisejících podřízených spisů, neřadí je, takže pořadové číslo podřízeného spisu
   není jedinečné ani klíč řazení. Rozhodnutí #67 zvolilo pro zobrazení pořadí vzniku, čemuž to
   neodporuje, ale číslo je informace, kterou model dnes zahazuje.
3. **Některé složky nejsou podřízené spisy.** `Spis` a `Poskytnuté informace` drží balík dokumentů
   patřících rodiči: vlastní spis úřadu, předaný. Kdyby byla každá podsložka podřízeným spisem,
   vznikly by dva spisy, které neexistují.
4. **Podřízené spisy se vnořují do podřízených spisů.** Nárok na náhradu újmy obsahuje vlastní žádost
   o informace a ta zase složku s balíkem.
5. **Ne každý soubor nese pořadové číslo.** Podřízený spis pojistné události pojmenovává soubory
   `Oznámení škodné události.docx` a `Příloha 01 - …` úplně bez čísla. Parser v napsané podobě hlásí
   každý z nich jako nečitelný.
6. **`99` je tady složka, ne soubor.** Drží deset vygenerovaných souhrnných PDF. Pravidlo ustálené
   v #75 se týkalo souborů.
7. **Tentýž dokument se objevuje na mnoha místech.** Jeden dopis je přílohou v pěti různých podřízených
   spisech. Právě na to je adresování obsahem a je to běžné, ne výjimečné.
8. **Název přílohy je často jen datum**, `03a - 30.04.2024.pdf`, takže příloha dává smysl jen se svým
   rodičovským úkonem.
9. **Obálky `.zfo` se objevují jako úkony i jako přílohy**, někdy obojí pro tutéž zprávu.
10. **Doručenky přicházejí jako samostatné soubory** `dorucenka_<id>.pdf`, bez pořadového čísla a bez
    zjevné vazby na úkon, ke kterému patří, kromě id.
