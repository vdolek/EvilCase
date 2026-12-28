# EC-0003: Jeden proces obsluhuje API, MCP i frontend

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
  frontendu v Blazoru ([SHR-0032](shared/SHR-0032-frontend-v-blazoru.md)).
- Stav drží databáze a souborový systém, server je bezstavový.
- Vše je same-origin, CORS není nikde. Neznámá cesta pod `/api` odpoví 404, nikdy `index.html`.
- Aplikace je monolit; hranice drží projekty a test vrstvení
  ([EC-0004](EC-0004-vrstvy-a-kontraktni-dto.md)).

Důvod uvádí SDD-001: týž proces znamená same-origin a ten drží obranu proti CSRF bez antiforgery
tokenu. PR #26 sám uvádí jen, co odpadlo: CORS a konfigurace adresy API.

## Zvažované alternativy

- **Frontend v druhém procesu.** Platilo do PR #26.
- **Samostatné služby.** SDD-001 volí monolit. Zdroje důvod neuvádějí.

## Důsledky

- Nasazuje se jeden proces v jednom image
  ([EC-0041](EC-0041-image-za-proxy-a-vyvojove-hodnoty.md)).
- Závislost vede z hostu do API, nikdy z API do frontendu.
- Obrana přihlášení přes cookie proti CSRF stojí na same-origin; druhý origin nebo CORS by vyžadoval
  jinou ([EC-0018](EC-0018-prihlaseni-cookie-a-rotujici-refresh-token.md)).
- MCP server sdílí s API proces, API tokeny i kontraktní DTO
  ([EC-0014](EC-0014-api-tokeny-a-mcp-server.md)).

## Zdroje

- PR #17, #26, #686
- [SDD-001](../sdd/sdd-001-architektura.md), oddíly Běhový model a Rozhodnutí
- [`.claude/rules/api.md`](../../.claude/rules/api.md)
