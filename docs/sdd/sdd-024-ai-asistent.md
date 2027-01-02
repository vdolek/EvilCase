# SDD-024 — AI asistent

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [004](sdd-004-validace-a-chyby.md),
  [005](sdd-005-api-konvence.md), [006](sdd-006-tenance-a-ucty.md),
  [018](sdd-018-prace-s-databazi.md), [019](sdd-019-stitky.md), [020](sdd-020-vzhled.md)

## Rozsah

Společný základ všeho, co v aplikaci dělá AI model: nastavení tenanta, klíč k poskytovateli, spotřeba
a strop. Model volá přepis souborů a kontrola pokynů pro AI (SDD-012). Modul, který model volá, a ceník drží SDD-001.

## Popis

### Nastavení

Nastavení patří tenantovi. Čte ho každý jeho uživatel, mění jen správce (role Admin, SDD-006).

- **Zapnutí.** Nový tenant má AI asistenta vypnutého. Zapnout ho jde jen s uloženým klíčem a stropem
  nad nulou.
- **Poskytovatel.** Dnes jen Anthropic; uživatel ho nemění.
- **Měsíční strop** v USD, nejvýše 100 000, na celé centy. Výchozí je nula.
- **Začátek období.** Datum a čas v pražském čase. Výchozí je začátek aktuálního měsíce.
- **Rychlý a silný model.** Vybírají se z ceníku aplikace; výchozí určuje ceník. Model, který
  z ceníku zmizel, nejde znovu uložit.
- **Model pro PDF a obrázky.** Který z obou je přepíše po uploadu (SDD-012). Výchozí je silný.
- **Kontrola pokynů pro AI.** Zda se nové texty souborů kontrolují (SDD-012). Výchozí je zapnutá.

### API klíč

- Klíč se před uložením ověří dotazem na seznam modelů poskytovatele, který nic nestojí. Klíč, který
  poskytovatel odmítl nebo nepotvrdil, se neuloží a dosavadní zůstane.
- Uložený klíč je zašifrovaný pro svého tenanta
  ([EC-0044](../adr/EC-0044-api-klic-ai-zasifrovany-v-databazi.md)). Aplikace z něj ukáže jen poslední
  čtyři znaky a okamžik uložení.
- Klíč jde nahradit a smazat. Smazání AI asistenta vypne, ostatní nastavení zůstane.
- Klíč zašifrovaný jiným klíčem nasazení aplikace nepřečte; správce ho vloží znovu.

### Zkouška spojení

- Zkouška se zeptá poskytovatele na seznam modelů. Ukáže, že je dostupný, že platí klíč a že klíč smí
  používat oba vybrané modely; u modelu s ohlášeným koncem ukáže i datum. Zůstatek kreditu neověří.
- Model nevolá, nic nestojí a do spotřeby se nepočítá. Spustí ji každý uživatel tenanta, jakmile je
  klíč uložený.

### Volání modelu

Funkce aplikace dostane model jen přes `IAiService`, s účelem a volbou rychlého nebo silného modelu.
Každé volání:

- proběhne jen se zapnutým AI asistentem a s útratou aktuálního období pod stropem; jinak skončí
  chybou a poskytovatele se neptá,
- má omezenou délku odpovědi, bez vlastního omezení funkce 4 096 tokenů,
- po odpovědi zapíše spotřebu: účel, poskytovatele, model, tokeny na vstupu, čtené z cache, zapsané do
  cache a na výstupu, cenu v USD, uživatele a čas. Zapíše ji i tehdy, když funkce svoji práci vrátí
  zpět.

Volání, na které poskytovatel neodpověděl, se nezapíše. Volání, která běží zároveň, mohou strop
překročit o svou cenu. Bez klíče, který jde přečíst, nebo s modelem mimo ceník funkce model nedostane.

Když poskytovatel odmítne klíč nebo ohlásí vyčerpaný limit či kredit účtu, nastavení si to zapíše a vrací
jako stav poskytovatele. Zruší ho první úspěšné volání a uložení nebo smazání klíče.

### Spotřeba a strop

- **Cena** se počítá z ceníku aplikace v okamžiku volání. Kde má model pro dlouhý vstup vyšší cenu, platí
  pro celé volání; do délky vstupu se počítají i tokeny z cache.
- **Období** trvá měsíc od nastaveného začátku a opakuje se ve stejný den a čas pražských hodin.
  V měsíci, který ten den nemá, začíná poslední den měsíce.
- **Útrata** období je součet zapsaných volání. Posunutý začátek ji přepočítá, i zpětně.
- **Strop:** od 80 % útraty přehled varuje, na 100 % se volání zastaví do začátku dalšího období.
- **Přehled** ukazuje vybrané období: útratu proti dnešnímu stropu a její rozpad podle účelu a modelu.
  Čte ho každý uživatel tenanta.

Zapsaná spotřeba se nemění a nemaže; hlídá to databáze (SDD-018).

### Obrazovka

Nastavení → AI asistent (`/settings/ai-assistant`) má kartu s nastavením a kartu Spotřeba. Kdo není
správce, vidí nastavení jen pro čtení, bez tlačítek pro klíč a bez uložení.

- Klíč se ukládá, nahrazuje a maže hned, vlastním tlačítkem; ostatní nastavení najednou tlačítkem
  Uložit nastavení. Rozepsané změny práce s klíčem nezahodí. Smazání potvrzuje okno.
- Bez klíče přepínač ani zkouška spojení nejdou použít.
- Zkouška platí pro uložené modely; po změně modelu čeká na uložení. Výsledek je u každého modelu
  zvlášť, model s ohlášeným koncem nese datum.
- Uložený model, který aplikace už nenabízí, zůstane ve výběru s poznámkou a uložit nejde.
- Když poskytovatel odmítá klíč nebo požadavky kvůli limitu útraty účtu, řekne nastavení, že přepis
  stojí a proč.
- Spotřeba se listuje po obdobích, dozadu k prvnímu zapsanému volání. Varování od 80 % a zpráva
  o zastavení na 100 % jsou jen u aktuálního období.
- Na mobilu je přepínač vedle nadpisu a řádek spotřeby nese účel, model, počet volání a cenu; tokeny
  jen na desktopu.

## Rozhodnutí

- Klíč, strop a modely: nastavení nasazení / nastavení tenanta v aplikaci. Platí nastavení tenanta.
- Kdo nastavení mění: kdokoli z tenanta / jen správce. Platí jen správce; rozhoduje o útratě.
- Cena volání: dotaz na poskytovatele / vlastní ceník. Platí vlastní ceník; poskytovatel cenu jednoho
  volání nevrací.
- Strop při souběhu: rezervace předem / kontrola zapsané útraty. Platí kontrola; rezervace by musela
  odhadnout délku odpovědi a uvolňovat se po pádu.
- API token a nastavení AI: smí / nesmí. Platí nesmí ani číst; token by jinak zapnul útratu.

## Dopady

Routy API drží SDD-005, stavy chyb SDD-004, zákaz API tokenu SDD-006, historizaci SDD-018.
