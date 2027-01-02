# SDD-001 — Architektura

- **Stav:** platí
- **Související SDD:** [002](sdd-002-logovani-a-observabilita.md),
  [003](sdd-003-testovani.md), [005](sdd-005-api-konvence.md),
  [006](sdd-006-tenance-a-ucty.md), [012](sdd-012-soubory.md), [018](sdd-018-prace-s-databazi.md)

## Rozsah

Celkový tvar aplikace: běhový model, projekty, vrstvy a povolené závislosti, technologie,
konfigurace a nasazení. Tvary API drží SDD-005, izolace tenantů SDD-006, souborové úložiště
SDD-012. `.claude/rules/` nese z tohoto návrhu invarianty pro práci s kódem.

## Popis

### Běhový model

Jedna aplikace, jeden proces. `EvilCase.Host` obsluhuje `/api/**` jako REST API, `/mcp` jako
MCP server pro AI agenty (SDD-023) a na každé jiné cestě vrací `index.html` frontendu. Frontend je Blazor WebAssembly: běží v prohlížeči
a se serverem mluví jen přes API, typovaným klientem (SDD-005).

Stav drží PostgreSQL; bajty souborů leží na souborovém systému, databáze nese jejich
metadata (SDD-012). Mimo databázi server stav nedrží: přihlášení nese JWT access token
a rotující refresh token v `__Host-` cookie (SDD-006).

Aplikace slouží jen vlastnímu originu a nemá CORS. Host posílá s každou odpovědí bezpečnostní
hlavičky; obsah souboru nese místo CSP aplikace vlastní `sandbox`. `Strict-Transport-Security`
posílá jen reverzní proxy. Sadu hlaviček popisuje
[SHR-0018](../adr/shared/SHR-0018-bezpecnostni-hlavicky.md), výjimky
[EC-0038](../adr/EC-0038-bezpecnostni-hlavicky-a-jeden-origin.md).

Nasazení je jeden kontejnerový image v compose stacku. Databáze do stacku nepatří;
connection string míří na existující PostgreSQL (`deploy/README.md`).

### Projekty

Kód žije v `src/`, řešení `EvilCase.slnx`:

| Projekt | Odpovědnost |
| --- | --- |
| `EvilCase.Host` | kompoziční root; jediný spustitelný projekt |
| `Api/EvilCase.Api` | kontrolery a HTTP pipeline, jako knihovna |
| `Api/EvilCase.Api.Contract` | DTO sdílená serverem i klientem |
| `Api/EvilCase.Api.Client` | typovaný klient generovaný ze zdrojů kontrolerů |
| `Api/EvilCase.Api.Client.Generator` | generátor klienta a analyzéry tvaru kontrolerů |
| `App/EvilCase.App` | Blazor WebAssembly frontend |
| `Business/EvilCase.Business` | business logika |
| `Business/EvilCase.Domain` | doménové jádro bez závislostí |
| `Data/EvilCase.Data` | EF Core model, přístup k databázi (SDD-018) |
| `Data/EvilCase.Data.Migrations` | migrace |
| `Common/EvilCase.Ai` | poskytovatelé AI modelů a jejich ceník; uzavřený modul za `IAiGateway` |
| `Common/EvilCase.Auth` | autentizace; uzavřený modul za `IAuthService` a `IApiTokenService` |
| `Common/EvilCase.Files` | souborové úložiště; uzavřený modul za `IFileBlobStore` |
| `Common/EvilCase.Formats` | čtení formátů souborů: datová zpráva, e-mail, archiv, sešit, podepsaný soubor |
| `Common/EvilCase.Analyzers` | analyzéry konvencí kódu |
| `Tests/EvilCase.Tests` | testy aplikace (SDD-003) |
| `Tests/EvilCase.Evals` | měření kvality AI skutečným modelem, jen ručně (SDD-003) |

### Vrstvy

```
Host → Api, App, Business, Ai, Auth, Files, Data, Data.Migrations
App → Api.Client → (HTTP) → Api → Business → Data
App → Formats
Api → Auth → Data ← Data.Migrations
Business → Files, Ai, Formats
Host, App, Api.Client, Api, Business, Auth, Formats → Api.Contract
App, Api.Client, Api, Business, Ai, Auth, Data, Data.Migrations, Api.Contract → Domain
```

- Šipka je přímá závislost; jiná neexistuje, ani tranzitivní. Host je kompoziční root a skládá
  zbytek.
- Zakázané směry drží testy vrstvení (SDD-003).
- Frontend renderuje a sbírá vstup; rozhoduje server.
- Tvary API — jediný zdroj pravdy v kontrolerech, generovaný klient, jedna sada modelů —
  drží SDD-005.
- Čisté doménové pravidlo žije v `Domain` a testuje se bez databáze (SDD-003).
- `EvilCase.Ai`, `EvilCase.Auth` a `EvilCase.Files` stojí mimo vrstvení. Auth zná jen Host a Api; ven vede
  přihlášení a relace (`IAuthService`), API tokeny (`IApiTokenService`), politiku autorizace
  API tokenem a zápis i čtení `__Host-` cookie. Files zná jen Host a Business; ven vede jen
  úložiště obsahu souborů (`IFileBlobStore`). Ai zná jen Host a Business; SDK poskytovatele modelů nezná nikdo
  jiný než Ai a ven vede jen `IAiGateway` ([EC-0043](../adr/EC-0043-ai-vrstva-nad-microsoft-extensions-ai.md)).
- `EvilCase.Formats` čte obsah souborů z bajtů v paměti. Nezná databázi, úložiště ani HTTP a běží i v prohlížeči.

### Technologie

.NET 11, ASP.NET Core, EF Core nad PostgreSQL, Blazor WebAssembly s vlastními primitivy a
vlastním CSS (SDD-020), Microsoft.Extensions.AI s SDK Anthropicu, NUnit. Logy a trasy serveru jdou přes `ILogger` a OpenTelemetry; export
přes OTLP je volitelný a zapíná ho prostředí (SDD-002).

### Konfigurace

Nastavení bez tajemství — vydavatel a publikum tokenu, jeho platnosti, lockout, přepínače
migrace a seedu, ceník AI modelů — jsou v `appsettings.json` a přepisují se proměnnými prostředí s prefixem
`EvilBrains__EvilCase__`. Secrets nasazených prostředí přicházejí jen z proměnných prostředí. Tajemství,
které v aplikaci zadává uživatel, leží v databázi zašifrované klíčem
`EvilBrains__EvilCase__Secrets__EncryptionKey` (EC-0044); bez něj aplikace nenastartuje. Vývojové
hodnoty nese `appsettings.Development.json`, vlastní `src/EvilCase.Host/.env` (EC-0041).
Neplatné nastavení hostu zastaví start a jmenuje klíč.

Aplikace běží v prostředí Production, Staging nebo Development; určuje ho
`ASPNETCORE_ENVIRONMENT` a bez něj platí Production. Staging se chová jako Production,
Development je jen pro vývoj. Mimo Production ho aplikace ukazuje v horní liště (SDD-020).

### Verze

`GET /version` vrací komukoli verzi, commit, jeho datum a datum sestavení. Release nese verzi
svého tagu, jiné publikované sestavení poslední release a počet commitů od něj, například
`1.2.3-edge.4`; lokální sestavení je `0.0.0` a data nezná. Tytéž údaje ukazuje aplikace
(SDD-016).

## Rozhodnutí

- Tvar: samostatné služby / monolit. Platí monolit; hranice drží projekty a testy vrstvení.
- Frontend: Blazor Server / Blazor WebAssembly. Platí WebAssembly; server je bezstavové API.
- Hosting frontendu: druhý proces / týž proces. Platí týž proces — same-origin drží CSRF
  obranu bez antiforgery tokenu (SDD-006).
- API klient: psaný ručně / generovaný z kontrolerů. Platí generovaný.
- Modely: business modely s mapováním na DTO / kontraktní DTO všude. Platí kontraktní DTO.
- Doménová logika: bohaté entity / služby nad schématem. Platí služby v `Business`
  s čistými pravidly v `Domain`; entity v `Data` jsou jen schéma.

## Dopady

—
