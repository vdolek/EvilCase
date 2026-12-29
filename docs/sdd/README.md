# SDD — návrhové dokumenty

SDD (software design document) závazně popisuje jednu oblast návrhu: co aplikace dělá a jak se
chová. Proč se tak rozhodlo, říká [ADR](../adr/README.md).

## Pravidla

- Česky, styl podle `.claude/rules/writing.md`; deklarativně, v přítomném čase.
- SDD říká pravidlo nebo omezení produktu, ne jak ho kód plní.
- SDD se mění ve stejném commitu jako chování, které popisuje.
- Struktura podle [sdd-000-template.md](sdd-000-template.md).
- Soubory `sdd-NNN-<slug>.md`, slug bez diakritiky.
- Příklady jen smyšlené.

## Seznam

| SDD | Téma |
| --- | --- |
| [001](sdd-001-architektura.md) | Architektura |
| [002](sdd-002-logovani-a-observabilita.md) | Logování a observabilita |
| [003](sdd-003-testovani.md) | Testování |
| [004](sdd-004-validace-a-chyby.md) | Validace a chyby |
| [005](sdd-005-api-konvence.md) | API konvence |
| [006](sdd-006-tenance-a-ucty.md) | Tenance a účty |
| [007](sdd-007-domenovy-model.md) | Doménový model |
| [008](sdd-008-cislovani.md) | Číslování |
| [009](sdd-009-spisy.md) | Spisy |
| [010](sdd-010-ukony.md) | Úkony |
| [011](sdd-011-kontakty.md) | Kontakty |
| [012](sdd-012-soubory.md) | Soubory |
| [013](sdd-013-komentare.md) | Komentáře |
| [015](sdd-015-dashboard.md) | Dashboard |
| [016](sdd-016-navigace-a-vzhled.md) | Navigace a vzhled |
| [017](sdd-017-seed-vzorovych-dat.md) | Seed vzorových dat |
| [018](sdd-018-prace-s-databazi.md) | Práce s databází |
| [019](sdd-019-stitky.md) | Štítky a nastavení |
| [020](sdd-020-vzhled.md) | Vzhled |
| [021](sdd-021-vyhledavani.md) | Vyhledávání |
| [022](sdd-022-export.md) | Export |
| [023](sdd-023-mcp-server.md) | MCP server |
| [024](sdd-024-ai-asistent.md) | AI asistent |

## Pořadí čtení

Architektura 001 jako první. Průřezová 002–005 a 018 platí pro každou změnu ve své oblasti;
základ 006–008 (tenance, model, číslování), agendy 009–013 a 019, aplikace 015–017, 020–022,
MCP server 023, AI asistent 024.
