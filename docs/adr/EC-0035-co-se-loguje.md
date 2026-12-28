# EC-0035: Co EvilCase přidává do záznamu požadavku

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Log ani trasa nesmějí vynést obsah, klíč ani osobní údaje. Co loguje každá .NET aplikace, říká
[SHR-0017](shared/SHR-0017-co-se-loguje.md). Použití jednorázového odkazu a volání MCP nástroje
neukazovaly, čeho se týkají.

## Rozhodnutí

- Business kód loguje počty běhu, přihlášení, zamčení, verdikt ověření podpisu a změnu při startu.
- Cesta odchozího požadavku zůstává ve jménu spanu jen u `.crl`, `.crt` a `.cer`.
- Požadavek přidá do svého záznamu a spanu, co trasa neukáže: cíl a uživatele jednorázového
  odkazu, jméno MCP nástroje a id cílů z pevného seznamu jmen.

Úplný popis nese [SDD-002](../sdd/sdd-002-logovani-a-observabilita.md).

## Zvažované alternativy

- **Ponechat cestu odchozího požadavku a maskovat známé tajné části.** Cesty skládá autorita
  uvedená v certifikátu a požadavek OCSP přes GET nese sériové číslo; neznámý tvar by prošel.
- **Zapsat argumenty MCP nástroje.** Argumenty nesou obsah spisů.

## Důsledky

- Záznam změn dat drží historie v databázi ([EC-0008](EC-0008-razitka-a-historie-v-databazi.md)).
- Nový identifikátor v argumentech MCP nástroje se přidává do seznamu v `McpRequestLog`.

## Zdroje

- [`RequestLoggingMiddleware.cs`](../../src/EvilCase.Host/RequestLoggingMiddleware.cs),
  [`OutgoingRequestSpans.cs`](../../src/EvilCase.Host/OutgoingRequestSpans.cs),
  [`SqlSpanName.cs`](../../src/Data/EvilCase.Data/SqlSpanName.cs),
  [`McpRequestLog.cs`](../../src/Api/EvilCase.Api/Mcp/McpRequestLog.cs)
