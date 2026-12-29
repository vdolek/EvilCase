# SDD-024 — AI asistent

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [004](sdd-004-validace-a-chyby.md),
  [005](sdd-005-api-konvence.md), [006](sdd-006-tenance-a-ucty.md),
  [018](sdd-018-prace-s-databazi.md)

## Rozsah

Společný základ všeho, co v aplikaci dělá AI model: nastavení tenanta a klíč k poskytovateli.
Modul, který model volá, a ceník drží SDD-001.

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

### API klíč

- Klíč se před uložením ověří dotazem na seznam modelů poskytovatele, který nic nestojí. Klíč, který
  poskytovatel odmítl nebo nepotvrdil, se neuloží a dosavadní zůstane.
- Uložený klíč je zašifrovaný pro svého tenanta
  ([EC-0044](../adr/EC-0044-api-klic-ai-zasifrovany-v-databazi.md)). Aplikace z něj ukáže jen poslední
  čtyři znaky a okamžik uložení.
- Klíč jde nahradit a smazat. Smazání AI asistenta vypne, ostatní nastavení zůstane.
- Klíč zašifrovaný jiným klíčem nasazení aplikace nepřečte; správce ho vloží znovu.

## Rozhodnutí

- Klíč, strop a modely: nastavení nasazení / nastavení tenanta v aplikaci. Platí nastavení tenanta.
- Kdo nastavení mění: kdokoli z tenanta / jen správce. Platí jen správce; rozhoduje o útratě.
- API token a nastavení AI: smí / nesmí. Platí nesmí ani číst; token by jinak zapnul útratu.

## Dopady

Routy API drží SDD-005, stavy chyb SDD-004, zákaz API tokenu SDD-006, historizaci SDD-018.
