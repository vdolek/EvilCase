# ADR-0048: Loguje se jeden záznam na požadavek API a výsledky, spany nesou jména bez obsahu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Log ani trasa nesmějí vynést obsah, klíč ani osobní údaje ([ADR-0029](0029-telemetrie-pres-opentelemetry.md)).
Business kód logoval každé založení, změnu i smazání, ačkoli totéž nese záznam požadavku. Span
databázového příkazu se jmenoval po databázi a span odchozího požadavku po metodě. Použití
jednorázového odkazu a volání MCP nástroje neukazovaly, čeho se týkají.

## Rozhodnutí

- Business kód loguje jen výsledek, který záznam požadavku neukáže: počty běhu, přihlášení,
  zamčení, verdikt ověření podpisu, změnu při startu. Založení, změnu ani smazání entity neloguje.
- Krok, který stojí za měření, je vlastní span s počty v atributech.
- Span databázového příkazu se jmenuje po operaci a tabulce, span odchozího požadavku po metodě,
  hostiteli a cestě. Cesta zůstává jen u `.crl`, `.crt` a `.cer`.
- Odchozí požadavek nenese kontext trasy (`traceparent`, `tracestate`).
- Požadavek přidá do svého záznamu a spanu, co trasa neukáže: cíl a uživatele jednorázového
  odkazu, jméno MCP nástroje a id cílů z pevného seznamu jmen.

Úplný popis nese [SDD-002](../sdd/sdd-002-logovani-a-observabilita.md).

## Zvažované alternativy

- **Logovat každý zápis business vrstvy.** Dřívější stav; záznam zdvojoval záznam požadavku.
- **Ponechat cestu odchozího požadavku a maskovat známé tajné části.** Cesty skládá autorita
  uvedená v certifikátu a požadavek OCSP přes GET nese sériové číslo; neznámý tvar by prošel.
- **Zapsat argumenty MCP nástroje.** Argumenty nesou obsah spisů.

## Důsledky

- Co uživatel udělal, se dohledá ze záznamu požadavku. Id nově založené entity záznam nenese.
- Záznam změn dat drží historie v databázi ([ADR-0009](0009-razitka-a-historie-v-databazi.md)),
  log ji nenahrazuje.
- Nový identifikátor v argumentech MCP nástroje se přidává do seznamu v `McpRequestLog`.

## Zdroje

- [`RequestLoggingMiddleware.cs`](../../src/EvilCase.Host/RequestLoggingMiddleware.cs),
  [`OutgoingRequestSpans.cs`](../../src/EvilCase.Host/OutgoingRequestSpans.cs),
  [`SqlSpanName.cs`](../../src/Data/EvilCase.Data/SqlSpanName.cs),
  [`McpRequestLog.cs`](../../src/Api/EvilCase.Api/Mcp/McpRequestLog.cs)
