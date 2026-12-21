# SDD-010 — Úkony

- **Stav:** platí
- **Milníky:** M4
- **Související SDD:** [008](sdd-008-cislovani.md), [009](sdd-009-spisy.md),
  [011](sdd-011-kontakty.md), [013](sdd-013-komentare.md), [019](sdd-019-stitky.md)

## Rozsah

Entita úkonu, směr a kontakt, stav, externí číslo jednací, stránky, řazení a mazání. Soubory
patří SDD-012, komentáře SDD-013.

## Popis

### Entita

Act: `CaseId`, `ActNumber` (SDD-008), `ExternalActNumber?`, název, explicitní datum (`DateOnly`),
popis, štítky (SDD-019), nepovinný kontakt (odesílatel příchozího, adresát odchozího úkonu)
a nepovinný směr `Incoming` / `Outgoing`. Směr a kontakt platí jen spolu: buď je vyplněné obojí,
nebo nic; jinak 400 s chybami u polí (SDD-004). Formulář i detail úkonu pojmenují kontakt podle
směru Odesílatel / Adresát, bez směru Kontakt. Nepovinný stav `InProgress` (Rozpracováno) /
`Sent` (Odesláno) na směru ani kontaktu nezávisí; bez stavu ukazuje aplikace „—“. Nový úkon vzniká
bez stavu, pokud ho založení nenese.

Délky: název nejvýše 256 znaků, popis 4000, externí číslo 128, číslo jednací 128. Povinné jsou
název a datum, v editaci i číslo jednací; ostatní pole jsou nepovinná. Nový úkon vzniká s dnešním
datem.

Datum úkonu je u příchozího úkonu den doručení, u odchozího den podání. Pole data to říká
nápovědou.

### Předvyplnění a upozornění

Výběr směru předvyplní kontakt z nadřízeného spisu, pokud je kontakt úkonu ještě prázdný; dál jde
volně změnit. Výběr odchozího směru předvyplní stav Rozpracováno, pokud je stav ještě prázdný;
API stav nikdy neodvozuje. Nese-li kontakt úkon i jeho spis a liší se, formulář i detail úkonu to hlásí
upozorněním, které jmenuje kontakt spisu; uložení to nebrání. Úkon bez kontaktu pod spisem
s kontaktem upozornění nevyvolá.

### Úkon ze souborů

Jeden úkon jde založit z jednoho či více souborů. Na detailu spisu nese karta úkonů v záhlaví
před Nový úkon tlačítko Úkon ze souborů, které otevře výběr souborů; prázdná karta ho nese vedle
Založit úkon. Soubory jde i přetáhnout na kartu úkonů: při tažení se zvýrazní jen ona
s „Pusťte soubory pro nový úkon“ a „Otevře se formulář nového úkonu s těmito soubory“. Podřízené
spisy ani komentáře soubory nepřijímají. Na mobilu karta tlačítko nenese a Úkon ze souborů je
v nabídce akcí spisu hned za Nový úkon. Výběr i přetažení otevřou formulář nového úkonu
s vybranými soubory.

Formulář nového úkonu nese na konci, za Popisem, sekci Soubory, i bez souborů z detailu spisu:
počet a celkovou velikost souborů a jejich řádky jako v kartě souborů (ikona typu, název,
velikost), každý s hvězdou hlavního souboru (SDD-012) a s Odebrat. Poslední řádek nabízí
přetažení dalších souborů a Přidat soubory, na mobilu jen Přidat soubory přes celou šířku;
sekce přijímá přetažené soubory.

- Hlavní je první soubor seznamu, i jediný. Hvězda hlavní soubor přesune nebo zruší; odebrání
  hlavního souboru udělá hlavním nový první soubor. Seznam, který hlavní soubor nemá, ho přidáním
  souborů nezíská, ledaže byl prázdný.
- Název úkonu se předvyplní názvem hlavního souboru bez přípony, u datové zprávy (ZFO) jejím
  předmětem. Změna hlavního souboru název odvodí znovu, jen pokud ho uživatel od
  předvyplnění neupravil; zrušení hlavního souboru název nechá. Název, který uživatel napsal, se
  nikdy nepřepíše.
- Datum je dnešní, směr a stav prázdné.
- Hlavní soubor, který je přijatou datovou zprávou, předvyplní datum dnem doručení zprávy (bez
  něj dnem dodání do schránky), externí číslo jednací číslem jednacím odesílatele, směr Příchozí
  a kontakt, jehož ID datové schránky je schránkou odesílatele. Bez takového kontaktu se
  předvyplní kontakt spisu jako při ruční volbě směru; nový kontakt nevznikne. Bez kontaktu spisu
  zůstane prázdný směr i kontakt. Zpráva, u jejíhož odesílatele kontakt chybí, ale schránku
  příjemce kontakt má, je odeslaná: předvyplní datum dnem dodání do schránky příjemce, tedy dnem
  podání, směr Odchozí a kontakt příjemce; externí číslo jednací nechá prázdné. Datum, externí
  číslo jednací, směr a kontakt, které uživatel od předvyplnění změnil, se nepřepíší; kontakt,
  který doplnila volba směru, předvyplnění nebrání.
  Doručenka nic nepředvyplní.
- Nad 100 souborů a soubor nad limit uploadu (SDD-012) formulář hlásí u seznamu a založení
  nedovolí.

Založení vytvoří úkon, nahraje do něj soubory v pořadí seznamu, nastaví hlavní soubor podle
formuláře a otevře detail úkonu. Soubor, který se nenahraje, úkon nezruší: detail úkonu ho
v kartě souborů jmenuje chybou, aby šel nahrát znovu.

### Externí číslo jednací

Úkon nese nejvýše jedno číslo jednací nebo spisovou značku, kterou mu dal úřad nebo soud:
nepovinný volný text bez vazby na kontakt. Zadává se už při založení úkonu i na jeho editaci.

### Stránky a řazení

- `/acts` — seznam úkonů napříč spisy: datum úkonu, název se spisem, hlavní soubor, směr, stav,
  kontakt a okamžik poslední změny. Hledací pole hledá v názvu, popisu, čísle úkonu
  a externím čísle úkonu, to porovnává bez mezer. Zužuje se hledáním, směrem, stavem (Vše, Bez stavu, Rozpracováno,
  Odesláno), rozsahem dat a štítkem; zúžení stavem nese jen tento seznam. Volba „Jen z otevřených spisů“ je
  ve výchozím stavu zapnutá a vynechá úkony uzavřených spisů. Výchozí řazení je podle data úkonu
  sestupně, 20 úkonů na stránku. Příchod na adresu seznamu nastaví všechny filtry podle adresy;
  co adresa nezmiňuje, má výchozí hodnotu.
- `/acts/new?case={id}` — založení, včetně štítků a souborů. Bez spisu v adrese formulář vyžaduje výběr spisu.
- `/acts/{actId}` — detail: štítky, údaje, komentáře (SDD-013), soubory (SDD-012). Záhlaví
  nese vedle směru stav; úkon bez stavu ho nenese. Nabídka vedle Upravit úkon nese
  Označit jako odesláno (jen u neodeslaného úkonu), Nový úkon ve spisu, Zkopírovat odkaz na úkon
  a Smazat úkon. Označit jako odesláno nastaví bez potvrzení stav Odesláno a dnešní datum (podle
  pražského času), ostatní údaje nechá být, a ohlásí „Úkon je označený jako odeslaný, datum je
  dnešní.“ Příchozí úkon si nechá den doručení a ohlásí se bez zmínky o datu. Datum mění jen
  tato akce u neodeslaného úkonu; stav Odesláno zvolený v editaci datum nechá.
  Nese pořadí úkonu ve spisu s přechodem na předchozí a další úkon a průběh spisu: nejvýše dva
  úkony před ním a dva po něm v pořadí výchozího řazení. Upozornění na odlišný kontakt spisu
  stojí v záhlaví kontaktu úkonu jako „Jiný než ve spisu“; kontakt spisu jmenuje po najetí myší.
- `/acts/{actId}/edit` — editace, včetně štítků.
- Založení i editace nesou stav jako přepínač Rozpracováno / Odesláno; klik na vybraný stav ho
  zruší.
- Seznam úkonů jde napříč spisy a zužuje se spisem, stavem spisu, kontaktem, štítkem, směrem,
  stavem a rozsahem dat; v detailu spisu je zúžený tímto spisem. Ukazuje datum, název, štítky (SDD-019), hlavní
  soubor, směr, stav, kontakt a okamžik poslední změny. V detailu spisu stojí kontakt na druhém
  řádku pod názvem místo vlastního sloupce; podobu tam řídí SDD-009.
- Každý seznam úkonů nese hned za názvem úzký sloupec Soubor s hlavním souborem úkonu (SDD-012):
  tlačítko v podobě barevné dlaždice typu souboru jako v kartě souborů, orámované barvou typu,
  které najetí myší ztmaví; jeho popisek a tooltip jmenují soubor; tooltip je bublina jako u porovnání verzí. Klik otevře náhled
  hlavního souboru se všemi jeho akcemi, bez listování ostatními soubory úkonu, a do detailu
  úkonu nevede. Změna v náhledu (přejmenování, nová verze, zrušení hlavního souboru, smazání) se
  v seznamu hned projeví. Úkon bez hlavního souboru má buňku prázdnou. Na mobilu stojí ikona
  vpravo vedle názvu. V detailu spisu je výchozí
  řazení podle data úkonu vzestupně, jinde sestupně; záhlaví sloupce řadí podle sebe a druhý klik
  otočí směr. Seznam je stránkovaný podle SDD-005 a nese celkový počet.

### Mazání

Mazání řídí matice v SDD-007; potvrzení jmenuje, co kaskáda bere.

## Rozhodnutí

- Kontakty úkonu: odesílatel a příjemce / jeden kontakt podle směru. Platí jeden.
- Směr a kontakt: nezávislé / jen spolu. Platí jen spolu.
- Stav a směr: jen u odchozích / nezávislé. Platí nezávislé; odchozí směr stav jen předvyplní.
- Kontakt odlišný od spisu: zákaz / upozornění. Platí upozornění.
- Řazení: datum + pořadové číslo / jen datum. Výchozí viditelné řazení je datum úkonu; shodná
  data řadí deterministicky `Created`.
- Externí číslo: jeden sloupec / N řádků s kontaktem. Platí jeden sloupec bez kontaktu.
- Nenahraný soubor při založení úkonu: zrušit úkon / ponechat úkon. Platí ponechat; detail úkonu
  soubor jmenuje.

## Dopady

—
