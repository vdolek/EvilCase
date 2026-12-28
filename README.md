# EvilCase

Systém pro vedení spisů správních a soudních řízení: spis nese úkony, podřízené spisy, jeden kontakt, cizí spisovou značku, štítky a komentáře; úkon nese své soubory s verzemi, kontakt, štítky a komentáře. Zatím je hotové: doménový model v PostgreSQL, přihlášení, frontend v Blazor WebAssembly pro spisy, úkony, kontakty, soubory, komentáře a dashboard nad nimi, štítky, hledání napříč aplikací, export dat tenanta a MCP server pro AI agenty.

> **Proprietární software, všechna práva vyhrazena.** Repozitář je veřejný ke čtení, ne k užití. Žádné právo software spouštět, kopírovat, upravovat ani šířit se neuděluje; viz [LICENSE.txt](LICENSE.txt). Než cokoli použijete, zeptejte se.

## Technologie

.NET 11, PostgreSQL, OpenTelemetry. Frontend je Blazor WebAssembly nad vlastními komponentami `Ec` a vlastním stylopisem; knihovny prohlížeče a písma instaluje pnpm při sestavení a servíruje je aplikace, bez CDN.

Vše obsluhuje jeden proces: `/api/*` jde do API, každá jiná cesta vrací aplikaci WebAssembly.

## Rozvržení repozitáře

Veškerý kód je v `src/` (solution `EvilCase.slnx`): `EvilCase.Host` je jediný spustitelný projekt, `Api/` drží API, jeho sdílené kontrakty a generovaného klienta, `App/` frontend, `Data/` model EF Core a migrace, `Common/` přihlášení, úložiště souborů a analyzátory kódu.

Úplná mapa projektů: [CLAUDE.md](CLAUDE.md); konvence: `.claude/rules/`. Nasazení: [deploy/README.md](deploy/README.md).

## Lokální vývoj

### Předpoklady

- .NET SDK podle `src/global.json`
- Node.js 26 nebo novější a pnpm ve verzi z `packageManager` v `src/App/EvilCase.App/package.json`: sestavení .NET spustí `pnpm install`, vygeneruje `wwwroot/lib` a `wwwroot/fonts` z `src/App/EvilCase.App/package.json`, přeloží TypeScript frontendu z `src/App/EvilCase.App/ts` do `wwwroot/js`, spojí stylopisy z `wwwroot/css` do `wwwroot/lib/ec.min.css` v pořadí a kaskádových vrstvách, které určuje `wwwroot/css/ec.css`, vykreslí ikony aplikace z `wwwroot/favicon.svg` do `wwwroot/icons` a na chybě typů selže. Potřebuje přístup k `registry.npmjs.org`.
- Docker pro `dotnet r test`. Testy si přes Testcontainers spustí vlastní PostgreSQL jako kontejner evilcase-test-db-<slug> a po skončení běhu ho zruší.
- Dostupný PostgreSQL pro spuštění aplikace a `dotnet r e2e`. Host při startu migruje databázi a neopakuje pokus, takže nedostupný server ho zastaví. `EvilBrains__EvilCase__Database__MigrateOnStartup=false` ho spustí bez databáze. Jednorázová databáze odpovídající připojovacímu řetězci v `appsettings.Development.json`:

  ```
  docker compose -f deploy/docker-compose.dev.yml up -d --wait
  ```
- Důvěryhodný vývojový certifikát: `dotnet dev-certs https --trust`

### Vývojové hodnoty

`src/EvilCase.Host/appsettings.Development.json` nese připojovací řetězec k vývojové databázi, podpisový klíč a administrátora `admin@evilcase.local` / `DevPassword123!`. Hodnoty platí jen lokálně; po klonu stačí spustit databázi a `dotnet r run`.

- Vlastní hodnoty patří do `src/EvilCase.Host/.env`, vzor je `.env.example` vedle něj. Soubor se necommituje.
- Klíče používají oddělovač proměnných prostředí: `A__B` odpovídá konfiguračnímu klíči `A:B`.
- `.env` se čte jen v prostředí Development a přebíjí `appsettings.Development.json`; proměnná prostředí, kterou exportujete sami, má přednost před oběma.
- Nasazená prostředí nastavují tytéž klíče jako skutečné proměnné prostředí.

### Sestavení a spuštění

Ze `src/`:

```
dotnet tool restore          # jednou na klon: `r` je lokální nástroj
dotnet r build
dotnet r run                 # https://localhost:5000 (Scalar UI na /scalar)
```

Registrace je zavřená, takže přihlášení potřebuje administrátora ze seedu podle `EvilBrains__EvilCase__Auth__Seed__Email` a `EvilBrains__EvilCase__Auth__Seed__Password`; seed ho založí v prázdné databázi i s účtem a tenantem.

`EvilBrains__EvilCase__Database__SeedSampleData=true` naplní tenanta bez spisů pseudonymizovaným vzorovým případem z `test-data/case-01-speeding.md`; v Development je zapnuté.

### Vše v Dockeru

`dotnet r run-docker` sestaví image z tohoto repozitáře a spustí ho s vlastním PostgreSQL na `http://localhost:8080`, se seedem `admin@evilcase.local` / `DevPassword123!`. Z předpokladů výše stačí SDK a Docker (image instaluje balíčky frontendu ve vlastní fázi s Node), bez `.env`, certifikátu i vlastní databáze. Podrobnosti v [deploy/README.md](deploy/README.md).

### Testy

`dotnet r test` potřebuje Docker, ne PostgreSQL výše. Testy razítek `Created` a `Updated` zapisují skutečné řádky a čtou, co do nich dala databáze; bez kontejneru selžou a řeknou, co chybí, nikdy se nepřeskočí. Každý běh si sestaví vlastní databázi z migrací a zase ji zruší.

```
dotnet r test                # jen testy
dotnet r e2e                 # testy v prohlížeči; potřebují vývojovou databázi výše
dotnet r ci                  # ai-check + adr-check + app-verify + format-check + build + test + e2e
```

`dotnet r e2e` publikuje host v konfiguraci Release, spustí ho v prostředí Production na `http://127.0.0.1:5180` proti databázi `evilcase_e2e` a projde ho Playwright na desktopu i mobilu. Databáze je jen pro tyto testy: host zakládá jejich uživatele jen do databáze bez uživatelů. Chromium se nainstaluje jednou příkazem `pnpm exec playwright install chromium` v `src/App/EvilCase.App`; `E2E_CHROMIUM_PATH` nasměruje Playwright na jiné nainstalované Chromium.

### Logování

Klon loguje do konzole a nikam nic neposílá. Logy a trasy jdou přes OTLP, když je v `.env` nastavené `OTEL_EXPORTER_OTLP_ENDPOINT`; proměnné pro Seq jsou v [deploy/README.md](deploy/README.md#telemetrie).

## Komunikace frontendu s API

Typované klienty v `EvilCase.Api.Client` generuje při sestavení source generator ze zdrojů kontrolerů API, takže se klient a server nemohou rozejít. Kontrolery jsou jediný zdroj pravdy, DTO sdílí `EvilCase.Api.Contract` a konvence kontrolerů vynucují analyzátory jako chyby. Aplikaci servíruje host API, takže volání jdou na stejný původ a CORS se neuplatní.

## Integrace přes REST

Integrace se přihlašuje osobním API tokenem. Založte ho v Nastavení → API tokeny (`/settings/api-tokens`) s názvem, rozsahem (Jen čtení nebo Čtení i zápis) a platností 30, 90 nebo 365 dní; token se ukáže jen jednou. Posílejte ho s každým požadavkem:

```
curl -H "Authorization: Bearer evc_…" "https://localhost:5000/api/cases?take=20"
```

Token jedná za svého uživatele včetně tenanta. Token jen pro čtení dostane na každý zápis 403, neznámý, zrušený nebo prošlý token 401. `/api/auth/**` a správa tokenů přijímají jen relaci prohlížeče. `/openapi/v1.json` popisuje každý endpoint i schéma Bearer a je ve všech prostředích anonymní.

## AI agenti přes MCP

`/mcp` je MCP server (Streamable HTTP) pro AI agenty s nástrojem pro každý zdroj REST kromě správy tokenů a archivu souborů. Přijímá jen API token; relace prohlížeče i přístupový token dostanou 401. Připojení Claude Code:

```
claude mcp add --transport http evilcase https://<host>/mcp --header "Authorization: Bearer <token>"
```

Token jen pro čtení vypíše a volá jen čtecí nástroje. Bajty souborů nástrojem nikdy nejdou: `create_file_upload_link` (nový soubor úkonu nebo nová verze souboru) a `create_file_download_link` vracejí jednorázovou URL platnou 10 minut s příkladem pro curl; upload je PUT surových bajtů. `read_file_text` vrací text textového souboru, PDF nebo DOCX po stránkách o 50 000 znacích.
