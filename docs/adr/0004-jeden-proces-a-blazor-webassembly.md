# ADR-0004: Jeden proces obsluhuje API, MCP i frontend v Blazor WebAssembly

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-01
- **Oblast:** Architektura
- **Důvod:** doložený

## Kontext

Frontend zprvu běžel jako samostatná aplikace na vlastní adrese (PR #17). Dva procesy znamenaly dvě
adresy, politiku CORS a adresu API v konfiguraci frontendu.

## Rozhodnutí

- `EvilCase.Host` je jediný spustitelný projekt a kompoziční root. Jeden proces obsluhuje `/api/**`
  jako REST API, `/mcp` jako MCP server pro AI agenty a na každé jiné cestě vrací `index.html`
  frontendu.
- Frontend je Blazor WebAssembly: běží v prohlížeči a se serverem mluví jen přes API. Server je
  bezstavové API; stav drží databáze a souborový systém.
- Vše je same-origin, CORS není nikde. Neznámá cesta pod `/api` odpoví 404, nikdy `index.html`.
- Aplikace je monolit; hranice drží projekty a test vrstvení
  ([ADR-0005](0005-vrstvy-a-kontraktni-dto.md)).

Důvod uvádí SDD-001: týž proces znamená same-origin a ten drží obranu proti CSRF bez antiforgery
tokenu. PR #26 sám uvádí jen, co odpadlo: CORS a konfigurace adresy API.

## Zvažované alternativy

- **Frontend v druhém procesu.** Platilo do PR #26.
- **Blazor Server.** SDD-001 volí WebAssembly a uvádí jen, že server je bezstavové API.
- **Samostatné služby.** SDD-001 volí monolit. Zdroje důvod neuvádějí.
- Proč Blazor, a ne jiný frontendový framework, zdroje neuvádějí.

## Důsledky

- Nasazuje se jeden proces v jednom image ([ADR-0027](0027-jeden-image-za-reverzni-proxy.md)).
- Závislost vede z hostu do API, nikdy z API do frontendu.
- Obrana přihlášení přes cookie proti CSRF stojí na same-origin; druhý origin nebo CORS by vyžadoval
  jinou ([ADR-0019](0019-prihlaseni-cookie-a-rotujici-refresh-token.md)).
- MCP server sdílí s API proces, API tokeny i kontraktní DTO
  ([ADR-0015](0015-api-tokeny-a-mcp-server.md)).

## Zdroje

- PR #17, #26, #686
- [SDD-001](../sdd/sdd-001-architektura.md), oddíly Běhový model a Rozhodnutí
- [`.claude/rules/api.md`](../../.claude/rules/api.md)
