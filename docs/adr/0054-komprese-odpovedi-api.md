# ADR-0054: Odpovědi API se komprimují; odpověď s tajemstvím ne

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

Statické soubory frontendu vydává `MapStaticAssets` předkomprimované, odpovědi API šly
nekomprimované. Komprese přes HTTPS otevírá útok BREACH: útočník, který vkládá vlastní text do
těla odpovědi s tajemstvím, spouští požadavky s přihlášením oběti a měří délku přenosu, tajemství
po znacích uhádne.

Tajemství v těle nese založení API tokenu (token a zadaný název v jedné odpovědi) a výsledek
MCP nástroje s jednorázovým odkazem. Přihlášení a obnova tokenu nesou v těle jen e-mail, roli
a platnost; tokeny jdou v cookie. Ostatní odpovědi nesou obsah spisů.

Požadavek z cizího webu přihlášení nenese: cookie jsou `__Host-` a `SameSite=Strict`, API token
jde v hlavičce. Zápis z jiného originu odmítá `CrossSiteWriteMiddleware`.

## Rozhodnutí

- `ResponseCompression` z ASP.NET Core, Brotli a gzip, úroveň `Fastest`, i pro HTTPS.
- Komprimuje se jen `application/json` a `application/problem+json` pod `/api`.
- `/api/api-tokens` se nekomprimuje. `/mcp` je mimo kompresi.
- Endpoint, který do těla odpovědi nově dá tajemství, se z komprese vyjímá.

## Zvažované alternativy

- Nekomprimovat přes HTTPS: za proxy je HTTPS každý požadavek, komprese by neplatila nikde.
- Komprimovat i `/api/api-tokens`: útok dnes nemá jak požadavek vyvolat, vyjmutí ale nic nestojí.
- `IHttpsCompressionFeature` v akci kontroleru: platí jen pro HTTPS a není vidět v pipeline.
  ASP.NET Core 11 nemá metadata, která by kompresi vypnula pro endpoint.
- Komprimovat obsah souborů: obrázky, zvuk, video a ZIP se už nezmenší a komprese naruší
  požadavky na rozsah (`Range`).

## Důsledky

- Obsah spisů v komprimovaných odpovědích chrání před BREACH jen to, že cizí web nepošle
  požadavek s přihlášením. Origin na stejném webu (jiná subdoména) cookie posílá u čtení.
- Komprese stojí procesor serveru.

## Zdroje

- `src/EvilCase.Host/Program.cs`, [SDD-005](../sdd/sdd-005-api-konvence.md)
- <https://learn.microsoft.com/aspnet/core/performance/response-compression>
