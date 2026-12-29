# SDD-002 — Logování a observabilita

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [008](sdd-008-cislovani.md), [012](sdd-012-soubory.md),
  [017](sdd-017-seed-vzorovych-dat.md)

## Rozsah

Co se loguje a co nikdy.

## Popis

### Pipeline

Server loguje do konzole vždy; logy a trasy vyváží přes OTLP, například do Seq, jen když
prostředí určí cíl. Prohlížeč loguje jen do své konzole, na server nic neposílá. Logují se
a trasují požadavky na `/api/**` a `/mcp`. Mimo ně se nikde neloguje nic, health checks včetně;
výjimka je výjimka nebo odpověď 5xx, ta se loguje vždy. Odpověď 4xx je varování.

Záznam požadavku nese metodu, trasu, hodnoty trasy, stav, trvání, uživatele a u tokenu jeho id
a název; span nese navíc adresu klienta. Z metody, z cesty bez trasy a z hodnot trasy záznam
vypouští řídicí a formátovací znaky. Co trasa neukáže, doplní požadavek sám:

- přes jednorázový odkaz na soubor id souboru nebo úkonu, verzi a uživatele, za kterého odkaz
  jedná,
- na `/mcp` jméno registrovaného nástroje a id spisu, úkonu, souboru, komentáře, kontaktu nebo
  štítku z jeho argumentů; jiné argumenty nikdy.

Trasa požadavku obsahuje jeho databázové dotazy a odchozí volání; ověření podpisu na pozadí
a úklid prošlých odkazů mají trasu vlastní. Span databázového příkazu se jmenuje po operaci
a tabulce (`SELECT FileAssets`), se schématem, kde ho příkaz jmenuje, nikdy po hodnotách ani komentářích. Span odchozího
požadavku se jmenuje po metodě,
hostiteli a cestě. Cesta zůstává jen u zveřejněného seznamu zneplatněných certifikátů a certifikátu
(`.crl`, `.crt`, `.cer`); jinou cestu v názvu i v URL nahrazuje `/…`. Odchozí požadavek nenese
kontext trasy (`traceparent`, `tracestate`).

Volání AI modelu má vlastní span podle standardu OpenTelemetry pro generativní AI. Nese model a počty
tokenů, nikdy text dotazu ani odpovědi.

Krok, který stojí za měření, je vlastní span s počty v atributech, ne stopky ve zprávě logu:
export tenanta, archiv souborů, ověření podpisu, zjištění stavu odvolání certifikátu a úklid
prošlých odkazů na soubory.

Každý vyvezený záznam i trasa nese prostředí, ve kterém aplikace běží
(SDD-001); do konzole se prostředí zapíše při startu.

### Co loguje business vrstva

Jen výsledek, který záznam požadavku neukáže. Založení, změnu ani smazání entity neloguje.

- Přihlášení: id uživatele; zamčení a znovupoužitý refresh token jako varování.
- Export tenanta: počty spisů, úkonů, kontaktů, štítků, verzí souborů a chybějících obsahů
  a velikost archivu (SDD-022).
- Archiv souborů: id úkonu nebo spisu a počet položek; přerušené odeslání jako chyba (SDD-012).
- Ověření podpisu datové zprávy: id souboru a výsledek; neznámý stav i nezjištěné datum
  zneplatnění jako varování s otiskem certifikátu (SDD-012).
- Ověření podpisů podepsaného souboru: id souboru, id podepsaného souboru a stav každého
  podpisu; neznámý stav i nezjištěné datum zneplatnění jako varování s otiskem certifikátu
  (SDD-012).
- Ověření podpisu na pozadí po nahrání: selhání jako varování s id souboru a číslem verze
  (SDD-012).
- Úklid prošlých odkazů na soubory: počet smazaných.
- Start aplikace: provedené migrace, založený administrátor (id, ne e-mail) a počty seedu
  vzorových dat nebo jeho přeskočení (SDD-017).

Varování a chyby se logují všude. Výjimka se loguje celá; u nečitelného textu souboru se loguje
jen id souboru a číslo verze, ne výjimka.

### Nikdy

Obsah souborů, těla komentářů, obsah reálných spisů, adresa jednorázového odkazu na soubor
(SDD-023), query string požadavku, těla požadavků a odpovědí, argumenty MCP nástroje, klíče
a osobní údaje jiné než volajícího. Log i trasa nesou identifikátory, ne obsah.

## Rozhodnutí

—

## Dopady

—
