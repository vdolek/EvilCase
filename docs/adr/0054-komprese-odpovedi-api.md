# ADR-0054: Z komprese je vyjmuté `/api/api-tokens` a `/mcp`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

Komprese odpovědí API a ochranu před BREACH určuje [SHR-0029](shared/SHR-0029-komprese-odpovedi-api.md).

Tajemství v těle odpovědi nese založení API tokenu (token a zadaný název v jedné odpovědi)
a výsledek MCP nástroje s jednorázovým odkazem. Přihlášení a obnova tokenu nesou v těle jen e-mail,
roli a platnost; tokeny jdou v cookie. Ostatní odpovědi nesou obsah spisů.

Požadavek z cizího webu přihlášení nenese: cookie jsou `__Host-` a `SameSite=Strict`, API token
jde v hlavičce. Zápis z jiného originu odmítá `CrossSiteWriteMiddleware`.

## Rozhodnutí

- Kompresi dělá `ResponseCompression` z ASP.NET Core, úroveň `Fastest`.
- `/api/api-tokens` se nekomprimuje. `/mcp` je mimo kompresi.
- Endpoint, který do těla odpovědi nově dá tajemství, se z komprese vyjímá.

## Zvažované alternativy

- Komprimovat i `/api/api-tokens`: útok dnes nemá jak požadavek vyvolat, vyjmutí ale nic nestojí.
- `IHttpsCompressionFeature` v akci kontroleru: platí jen pro HTTPS a není vidět v pipeline.
  ASP.NET Core 11 nemá metadata, která by kompresi vypnula pro endpoint.
- Komprimovat obsah souborů: obrázky, zvuk, video a ZIP se už nezmenší a komprese naruší
  požadavky na rozsah (`Range`).

## Důsledky

- Obsah spisů v komprimovaných odpovědích chrání před BREACH jen to, že cizí web nepošle
  požadavek s přihlášením. Origin na stejném webu (jiná subdoména) cookie posílá u čtení.

## Zdroje

- `src/EvilCase.Host/Program.cs`, [SDD-005](../sdd/sdd-005-api-konvence.md)
