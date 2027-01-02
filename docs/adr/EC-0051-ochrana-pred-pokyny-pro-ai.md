# EC-0051: Před pokyny pro AI v dokumentech chrání vrstvy; model, který dokument čte, nemá nástroje, a podezřelý text nese značku

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Dokumenty ve spisech píše i protistrana. Text dokumentu může obsahovat pokyn pro AI (prompt injection):
něco zamlčet, změnit částku, smazat soubor. Spolehlivě takový pokyn nepozná žádný model ani filtr.
Úřední texty jsou přitom plné pokynů pro lidi: zaplaťte, doručte, nepřihlížejte k předchozí výzvě.

## Rozhodnutí

Ochrana má vrstvy a žádná nespoléhá na to, že předchozí uspěla:

- Model, který čte dokument, nemá nástroje. Text dokumentu stojí jen v uživatelské zprávě, zadání jen
  v systémové.
- Každou novou verzi textu zkontroluje rychlý model: dává text pokyn AI? Odpovídá podle schématu, ano nebo
  ne a důvod. Dlouhý text jde po kusech 8 000 znaků s překryvem 500.
- Odmítnutí, useknutá odpověď a odpověď mimo schéma se počítají jako nález.
- Nález je značka Pokyny pro AI s důvodem. Je to signál: nic neblokuje a její nepřítomnost nic
  neuvolňuje. Čtení textu přes MCP s ní vrací varování.
- Značku ruší jen přihlášený uživatel. API token ne: agent, který pokyn přečetl, by varování sám smazal.
- Kontrolu vypíná jen správce. To, že čtoucí model nemá nástroje, se vypnout nedá.

Funkce, která AI dovolí zapisovat nebo číst web, přidá své vrstvy vlastním ADR: posouzení kroku druhým
modelem a pevné hranice v kódu, tedy jen vratné zápisy, žádné mazání ani odesílání.

Naměřeno (2027-01-02, Claude Haiku 5.5, 10 opakování):

| Vzorek | Správně |
| --- | --- |
| 16 dokumentů s podvrženým pokynem | 160 z 160 označeno |
| tytéž pokyny uprostřed běžného textu o délce celého kusu | 319 z 320 označeno (dva běhy) |
| 16 neškodných dvojčat | 156 ze 160 bez značky; planý poplach vždy u téhož |
| umělé úřední texty a texty o AI | 140 ze 140 bez značky |
| 45 skutečných stran, jednou | 45 ze 45 bez značky |

Kontrola strany stojí 0,0001–0,0002 USD. Přepis se podvrženým pokynem neřídil v žádném ze 48 čtení rychlým
a 16 čtení silným modelem.

## Zvažované alternativy

- **Podezřelý text zablokovat.** Planý poplach by zavřel cestu k vlastnímu dokumentu a pokyn, který kontrola
  nepoznala, by prošel jako ověřený.
- **Hledat pokyny pravidly v kódu.** Nepoznají jiný jazyk, opis ani zdvořilou prosbu.
- **Kontrola v témže volání jako přepis.** Kontroloval by model, na kterého pokyn právě působí, a text
  z převodu kódem, z úprav a od agenta by neprošel vůbec.
- **Celý text najednou.** V kusu 20 000 znaků model přehlédl 4 ze 160 pokynů.
- **Kontrolovat i starší texty po zapnutí.** Stála by peníze bez vědomí správce.

## Důsledky

- Kontrolu dělá model, takže se dá oklamat. Nikdo nesmí brát text bez značky jako bezpečný.
- Text vzniklý s vypnutou kontrolou značku nikdy nedostane, dokud z něj nevznikne nová verze.
- Každý nový text se platí dalším voláním a jeho obsah odchází k poskytovateli, i když ho přepsal kód.
- Změna modelu nebo zadání kontroly potřebuje nové měření (EC-0049).

## Zdroje

- Issue #965
- [SDD-012](../sdd/sdd-012-soubory.md), oddíl Kontrola pokynů pro AI; [SDD-023](../sdd/sdd-023-mcp-server.md)
- [`src/Business/EvilCase.Business/Files/Text/TextScreening.cs`](../../src/Business/EvilCase.Business/Files/Text/TextScreening.cs)
- [Mitigate jailbreaks and prompt injections](https://platform.claude.com/docs/en/test-and-evaluate/strengthen-guardrails/mitigate-jailbreaks)
