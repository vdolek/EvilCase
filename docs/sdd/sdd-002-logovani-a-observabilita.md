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

Trasa požadavku obsahuje jeho databázové dotazy a odchozí volání; ověření podpisu na pozadí má
trasu vlastní. Span databázového příkazu se jmenuje po operaci a tabulce (`SELECT FileAssets`),
nikdy po hodnotách. Span odchozího požadavku se jmenuje po metodě, hostiteli a cestě. Cesta
zůstává jen u zveřejněného seznamu zneplatněných certifikátů a certifikátu (`.crl`, `.crt`,
`.cer`); jinou cestu v názvu i v URL nahrazuje `/…`. Odchozí požadavek nenese
kontext trasy (`traceparent`, `tracestate`).

Každý vyvezený záznam i trasa nese prostředí, ve kterém aplikace běží
(SDD-001); do konzole se prostředí zapíše při startu.

### Co loguje každá agenda

Každý zápis business vrstvy — založení, změna, smazání — loguje identifikátory dotčených
entit, v každé agendě stejně. Výjimkou je seed vzorových dat, který loguje jen počty.

### Zvlášť loguje

- Založení spisu a úkonu: přidělené `CaseNumber` / `ActNumber` a id entity (SDD-008).
- Souborové úložiště: zápis blobu s cestou a velikostí, smazání s cestou (SDD-012).
- Verze souboru: uložení s číslem verze, id souboru a velikostí, smazání s číslem verze a id
  souboru (SDD-012).
- Archiv souborů: odeslání s id úkonu a počtem položek; přerušené odeslání jako chyba
  (SDD-012).
- Ověření podpisu datové zprávy: id souboru a výsledek; neznámý stav i nezjištěné datum
  zneplatnění jako varování s otiskem certifikátu (SDD-012).
- Ověření podpisů podepsaného souboru: id souboru, id podepsaného souboru a výsledek každého
  podpisu; neznámý stav i nezjištěné datum zneplatnění jako varování s otiskem certifikátu
  (SDD-012).
- Ověření podpisu na pozadí po nahrání: selhání jako varování s id souboru a číslem verze
  (SDD-012).
- Seed vzorových dat: začátek, výsledek a počty založených entit (SDD-017).

### Nikdy

Obsah souborů, těla komentářů, obsah reálných spisů, adresa jednorázového odkazu na soubor
(SDD-023), query string požadavku. Log i trasa nesou identifikátory, ne obsah.

## Rozhodnutí

—

## Dopady

—
