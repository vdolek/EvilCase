# ADR-0015: Integrace a AI agenti se přihlašují osobním API tokenem; MCP server běží v témže procesu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-30
- **Oblast:** API a integrace
- **Důvod:** potvrzený vlastníkem

## Kontext

Prohlížeč se přihlašuje cookie (ADR-0019). Integrace a AI agent cookie nemají a potřebují vlastní
přihlášení. Agent k tomu potřebuje nástroje nad daty a cestu k obsahu souborů do 150 MB.

## Rozhodnutí

- Integrace a AI agent se přihlašují osobním API tokenem v hlavičce `Authorization: Bearer`.
  Token jedná jako jeho uživatel v jeho tenantu, nese oprávnění jen čtení, nebo čtení i zápis,
  a povinnou platnost 30, 90 nebo 365 dní. Uloží se jen jeho SHA-256.
- MCP server běží v procesu aplikace na `/mcp` (ADR-0004), na oficiálním SDK protokolu a bez
  stavu. Přijme jen API token.
- Nástroje MCP pokrývají zdroje REST API a berou i vracejí jeho kontraktní DTO a chyby (ADR-0014).
- Obsah souboru nejde argumentem ani výsledkem nástroje, jen jednorázovým odkazem na 10 minut.
  Výjimka je text z `read_file_text`.

## Zvažované alternativy

- **OAuth; obsah souboru v argumentech a výsledcích nástrojů; token bez platnosti.**
  Důvod potvrdil vlastník: nejdřív API tokeny, OAuth později; obsah souboru má jedinou cestu, aby
  agent nevolil mezi dvěma; token musí mít platnost.
- **Pomalý hash tokenu jako u hesla.** Platí SHA-256: 256 náhodných bitů nejde uhodnout
  a ověření běží při každém požadavku (SDD-006).
- **Tajemství odkazu v cestě.** Platí query string: log požadavku nese jen cestu (SDD-023).

## Důsledky

- Token jen pro čtení vidí a volá jen nástroje pro čtení; soubor přesto stáhne.
- Požadavky s tokenem nemají limit požadavků a uzamčení účtu token nezastaví.
- O změnách agenta svědčí jen log s id a názvem tokenu.
- Nový zdroj REST API nese i nástroj MCP, pokud ho SDD-023 nevyjímá.

## Zdroje

- PR #682, #686
- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md), oddíly API tokeny a Rozhodnutí
- [SDD-023](../sdd/sdd-023-mcp-server.md), [SDD-005](../sdd/sdd-005-api-konvence.md)
- [`README.md`](../../README.md), oddíly Integrations over REST a AI agents over MCP
