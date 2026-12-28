# EC-0002: Doménový model stojí na spisu, úkonu a souboru úkonu; id je UUIDv7

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-10
- **Oblast:** Produkt a rozsah
- **Důvod:** potvrzený vlastníkem

## Kontext

Spis řízení v čase roste: přibývají úkony a dokumenty a pod hlavním řízením se větví podřízená.
Přepis reálného spisu do testovacích dat ukázal vlastnosti, které tehdejší model nedržel (PR #80).

## Rozhodnutí

- Spis (`Case`) je jedno řízení; spisy tvoří hierarchii přes volitelného rodiče, do libovolné
  hloubky.
- Úkon (`Act`) je jedno podání, rozhodnutí, vyrozumění nebo výzva. Nese nejvýše jeden kontakt se
  směrem; platí obojí, nebo nic. Spis nese nejvýše jeden kontakt, bez směru.
- Soubor (`FileAsset`) patří právě jednomu úkonu ([EC-0011](EC-0011-soubory-jen-na-ukonech.md)).
- Kontakt je plochý a sdílený napříč spisy; komentář a štítek visí na spisu nebo úkonu.
- Spis nese nejvýše jednu cizí spisovou značku a úkon jedno cizí číslo jednací, obojí volný text.
  Vlastní čísla přiděluje aplikace v pevném tvaru.
- Id je UUIDv7 generované aplikací; URL nesou UUID, nikdy čísla.
- Souběžný zápis nehlídá žádný token; poslední zápis vyhrává.
- České pojmy domény a anglické názvy v kódu spojuje slovník v SDD-007.

Důvod potvrdil vlastník: model kopíruje skladbu reálného spisu a vzorového případu. SDD
uvádějí možnosti a volbu, ne důvod; k UUIDv7 říká SDD-007 jen, že pořadí vzniku je i pořadím id.

## Zvažované alternativy

- **Symetrická relace mezi spisy.** Nahradila ji rodičovská hierarchie (PR #270, #330, #417).
- **Více externích čísel s kontaktem.** PR #485 je nahradil jedním sloupcem bez kontaktu.
- **Odesílatel a příjemce jako dva kontakty.** PR #486 je nahradil jedním kontaktem na
  spisu a jedním kontaktem se směrem na úkonu.
- **Id ze sekvence, token konkurence, číslo v URL, konfigurovatelné vzory čísel.** SDD-007, SDD-016
  a SDD-008 je jmenují a volí opak.
- U žádné z těchto alternativ zdroje důvod neuvádějí.

## Důsledky

- Smazání spisu maže kaskádou celý podstrom se vším, co k němu patří.
- Souběžná editace téhož záznamu přepíše starší změnu bez upozornění.
- Ruční přepis čísla nemění adresu záznamu.

## Zdroje

- PR #80, #270, #330, #417, #485, #486
- Dřívější `docs/product/vision.md`, oddíl Doménový model
- [SDD-007](../sdd/sdd-007-domenovy-model.md), [SDD-008](../sdd/sdd-008-cislovani.md),
  [SDD-016](../sdd/sdd-016-navigace-a-vzhled.md), oddíly Rozhodnutí
