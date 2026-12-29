# Nasazení

Aplikace běží jako jeden kontejnerový image publikovaný do `ghcr.io/vdolek/evilcase`.

## Image

Sestavuje se z `Dockerfile` v kořeni repozitáře; kontext sestavení je kořen a solution leží v `src/`. `.dockerignore` vynechá vše mimo `src/` kromě `LICENSE.txt`.

- `node:26-alpine` instaluje balíčky pnpm a spouští `build-libs.mjs`, `build-styles.mjs` a `build-icons.mjs`: knihovny frontendu, písma, moduly přeložené ze `src/App/EvilCase.App/ts`, balík stylopisů a ikony aplikace do `wwwroot`. Typy nekontroluje; to dělá sestavení v CI. Hlavní verzi Node.js pro CI určuje `src/App/EvilCase.App/.node-version`, pro image tag `node` v `Dockerfile`; změna hlavní verze mění obojí.
- `sdk:11.0` obnoví a publikuje `EvilCase.Host` se `SkipFrontendLibs=true` a `wwwroot` bere z fáze Node. Balík Blazor WebAssembly přijde s ním. Host je předkompilovaný (ReadyToRun) pro `linux-musl` a architekturu z `TARGETARCH`, kterou nastavuje BuildKit ([SHR-0015](../docs/adr/shared/SHR-0015-predkompilovany-image-dotnet.md)).
- `aspnet:11.0-alpine` ho spouští pod uživatelem image bez práv roota na portu 8080. Vstupní bod je `EvilBrains.EvilCase.Host.dll`; `src/Directory.Build.props` assembly přejmenovává.
- Publikace hostu vynechává `appsettings.Development.json` a `appsettings.Testing.json`.
- `HEALTHCHECK` volá `/health/live` požadavkem HEAD přes `wget` z BusyBoxu.
- `tzdata` nese `Europe/Prague`, zónu, ve které aplikace počítá s časem; bez ní host nenastartuje.
- Kořen úložiště nahraných souborů `/var/lib/evilcase/files` vzniká pro uživatele image a je pevný.

## Tagy v registru

`.github/workflows/Docker.yml` volá `CI.yml` jako znovupoužitelné workflow a sestavuje, jen když projde, takže se nic nepublikuje z commitu, který neprošel lintem, sestavením nebo testy.

Když publikuje image z `master` nebo z vydání, `.github/workflows/docker-home.yml` spustí workflow `update-app` v `docker-home`, které nasadí `edge` na staging a vydání do produkce. Potřebuje secret `DOCKER_HOME_TOKEN` v prostředí `docker-home` (sekce [Token nasazení](#token-nasazení-docker_home_token)), fine-grained token s *Actions: Read and write* jen na `docker-home`; když chybí nebo vypršel, workflow selže a image nikdo nenasadí, dokud někdo ručně nespustí `Update docker-home` s `edge` nebo vydanou verzí.

| Spouštěč | Tagy |
| --- | --- |
| Push do `master`, který mění i něco mimo `docs/adr/` | `edge`, `master-<sha>` |
| Týdně, v pondělí 03:17 UTC, z `master` bez cache sestavení | `edge` |
| Publikované vydání `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| Publikované předběžné vydání | jen verze, nikdy `latest` |
| Ruční spuštění z jiné větve | název větve |

Týdenní sestavení přináší do `edge` aktualizace balíčků, které poslední fáze instaluje přes `apk add`; `latest` je dostane s dalším vydáním. Základní image jsou v `Dockerfile` připnuté na digest a posouvá je až sloučený pull request od Renovate. `src/global.json` a image SDK posouvá Renovate jedním pull requestem ze skupiny `.NET SDK`; image přijde hned, `global.json` po třídenním odkladu. SDK v image nesmí být starší než verze v `global.json`, jinak pull request neprojde CI ([SHR-0028](../docs/adr/shared/SHR-0028-pripnute-zakladni-image.md)). Vydání se sestavuje bez sdílené cache, do které může zapsat kterékoli workflow repozitáře.

Pravidlo pro ruční spuštění zajišťuje, že takový běh odpovídá aspoň jednomu tagu: prázdný seznam tagů nic nepushne a atestace původu nemá digest k podpisu.

Tag vydání se přes argument sestavení `VERSION` stává i verzí assembly; každé jiné publikované sestavení je `<poslední vydání>-edge.<počet commitů od něj>`. `SOURCE_REVISION` a `SOURCE_DATE` nesou commit a jeho datum, `BUILD_DATE` datum sestavení. Sestavení bez argumentů je `0.0.0`. `GET /version` odpoví všemi čtyřmi komukoli. Bez MinVer a GitVersion; `.git` v kontextu sestavení není.

Prohlášení o původu je uložené na GitHubu, ne v registru. Ověření: `gh attestation verify oci://ghcr.io/vdolek/evilcase --repo <owner>/<repo>`.

## Konfigurace

Tři klíče pod `EvilBrains:EvilCase:Hosting` přizpůsobí pipeline tomu, co stojí před ní:

- `BehindReverseProxy` (výchozí `false`) zavolá jako první `UseForwardedHeaders` s vyprázdněnými `KnownProxies`, `KnownIPNetworks` nastavenými na `KnownProxyNetworks` a `ForwardLimit = 1`. Zapnutý klíč bez `KnownProxyNetworks` zastaví host při startu.
- `KnownProxyNetworks` (výchozí prázdné) uvádí rozsahy CIDR, například `10.244.0.0/16`. Se zapnutým `BehindReverseProxy` jsou povinné a přeposlané hlavičky se berou jen z adres v nich. Jako proměnné prostředí jsou položky `EvilBrains__EvilCase__Hosting__KnownProxyNetworks__0`, `__1` a tak dál; jedna hodnota bez indexu zastaví host při startu, stejně jako chybný rozsah. Za ingressem clusteru je to rozsah, ze kterého se proxy připojuje. Se špatným rozsahem vidí aplikace jako klienta proxy: všichni uživatelé sdílejí jeden oddíl limitu přihlášení a každý požadavek vypadá jako prosté HTTP.
- `HttpsRedirection` (výchozí `true`) vypne `UseHttpsRedirection` tam, kde už přesměrovává něco před aplikací. `/health/*` je z přesměrování vyjmuté vždy.

Jednorázové odkazy na soubory, které vydává MCP server, jsou absolutní URL ze schématu a hostitele požadavku na `/mcp`. `AllowedHosts` (klíč nejvyšší úrovně) uvádí hostitele, kterým aplikace odpovídá; produkce ho nastavuje na veřejného hostitele a `localhost`, který volá kontrola zdraví kontejneru. Za proxy dodá `BehindReverseProxy` schéma z `X-Forwarded-Proto`; hostitel je hlavička `Host`, takže proxy přeposílá původní.

## Výměna klíčů a tokenů

Klíč nebo token se mění jen při podezření na únik nebo při vypršení ([SHR-0013](../docs/adr/shared/SHR-0013-zranitelnosti-a-klice.md)). Proměnné níže jsou proměnné `.env` stacku Compose; po změně `.env` je nasadí `docker compose up -d`.

### Klíč JWT (`EVILCASE_JWT_KEY`)

Nový klíč má aspoň 32 znaků, například výstup `openssl rand -base64 48`. Zapíše se do `.env` a stack se nasadí znovu.

Výměna zneplatní každý vydaný přístupový token; žije nejvýš 15 minut. Prohlížeč na odmítnutí sám obnoví relaci refresh tokenem, který výměnu přežije, a požadavek zopakuje. Nahrání souboru se neopakuje: to, které právě běží, selže a uživatel ho spustí znovu. API tokeny a jednorázové odkazy na soubory na klíči nezávisejí. Instance s různými klíči si navzájem odmítají tokeny. Při víc instancích se proto všechny zastaví dřív, než první nastartuje s novým klíčem, například strategií Recreate nebo škálováním na nulu; postupná aktualizace se tu nepoužije.

### Šifrovací klíč (`EVILCASE_ENCRYPTION_KEY`)

Klíč šifruje tajemství uložená v databázi, dnes API klíč poskytovatele AI ([EC-0044](../docs/adr/EC-0044-api-klic-ai-zasifrovany-v-databazi.md)). Je to 32 bajtů v Base64, výstup `openssl rand -base64 32`. Bez něj nebo s neplatnou hodnotou aplikace nenastartuje. Kopie patří mimo server: záloha databáze bez něj uložená tajemství neobnoví.

Nový klíč se zapíše do `.env` a stack se nasadí znovu. Co zašifroval starý klíč, aplikace už nepřečte; správce každého tenanta vloží API klíč znovu v *Nastavení → AI asistent*, do té doby AI asistent nepracuje. Při úniku šifrovacího klíče se vymění i API klíč u poskytovatele. Instance musí mít klíč stejný; při víc instancích se všechny zastaví dřív, než první nastartuje s novým.

### Heslo databáze (`EVILCASE_CONNECTION_STRING`)

Heslo role se změní v PostgreSQL příkazem `\password <role>` v `psql`, který heslo nevypíše ani neuloží do historie, pak se zapíše do připojovacího řetězce v `.env` a stack se nasadí znovu.

Od změny hesla do restartu otevřená spojení v poolu dál fungují a každé nové spojení selže. Restart hned po změně hesla tu dobu zkrátí na sekundy.

### Klíč příjemce telemetrie (`OTEL_EXPORTER_OTLP_HEADERS`)

V příjemci, například v Seq, vznikne nový klíč, zapíše se do `OTEL_EXPORTER_OTLP_HEADERS`, stack se nasadí znovu a starý klíč se v příjemci smaže.

Aplikaci výměna nerozbije nic. Logy a trasy, které se odeslaly se smazaným klíčem, příjemce zahodí; v tomto pořadí žádné takové nejsou.

### Token nasazení (`DOCKER_HOME_TOKEN`)

Token je secret prostředí `docker-home` tohoto repozitáře (*Settings → Environments → docker-home*). Prostředí zakládá vlastník ručně a povoluje v něm jen větev `master` (*Deployment branches and tags → Selected branches and tags → `master`*). Secret repozitáře stejného jména existovat nesmí: přečetl by ho workflow z kterékoli větve ([SHR-0027](../docs/adr/shared/SHR-0027-token-nasazeni-v-prostredi.md)).

Na GitHubu vznikne nový fine-grained token s *Actions: Read and write* jen na `docker-home` a uloží se do secretu `DOCKER_HOME_TOKEN` v prostředí `docker-home`. Starý token se pak na GitHubu zruší.

Dokud secret nese neplatný token, publikovaný image nikdo nenasadí (sekce [Tagy v registru](#tagy-v-registru)). Image, který se mezitím publikoval, nasadí ruční spuštění `Update docker-home` z větve `master`.

### Klíč GitHub App (`AUTOMERGE_APP_PRIVATE_KEY`)

Privátní klíč GitHub App, přes kterou workflow `Renovate merge` slučuje pull requesty od Renovate ([SHR-0040](../docs/adr/shared/SHR-0040-renovate.md)). Je to secret prostředí `automerge` tohoto repozitáře a vedle něj je variable `AUTOMERGE_APP_CLIENT_ID`. Prostředí povoluje jen větev `master`.

V nastavení App vygenerujte nový klíč (_Generate a private key_), nahraďte jím secret v každém prostředí `automerge`, které App používá, a starý klíč zrušte. Při úniku zrušte starý hned po vygenerování nového, až potom měňte secrety. Dokud secret neplatí, pull requesty od Renovate se samy neslučují.

### Heslo uživatele a heslo ze seedu

`EVILCASE_SEED_PASSWORD` se čte jen při startu proti databázi bez uživatelů. Jeho změna v `.env` heslo existujícího účtu nezmění. Uživatel si heslo mění v aplikaci v *Nastavení → Účet*; zapomenuté heslo se mění v databázi. Hash vznikne mimo repozitář, protože jeho analyzátory sestavení skriptu zastaví. Heslo se zadá bez opisu na obrazovku a do historie shellu se nedostane:

```
cat > hash.cs <<'X'
#:sdk Microsoft.NET.Sdk.Web
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
Console.WriteLine(new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 })).HashPassword(null!, Console.ReadLine()!));
X
read -rs password && printf '%s\n' "$password" | dotnet run hash.cs; unset password
```

```sql
BEGIN;
UPDATE "UserPasswords" SET "Hash" = '<hash>'
  WHERE "UserId" = (SELECT "Id" FROM "Users" WHERE "Email" = '<e-mail malými písmeny>');
UPDATE "RefreshTokens" SET "RevokedAt" = now() WHERE "RevokedAt" IS NULL
  AND "UserId" = (SELECT "Id" FROM "Users" WHERE "Email" = '<e-mail malými písmeny>');
COMMIT;
```

Druhý příkaz odhlásí uživatele na všech zařízeních nejpozději do 15 minut, až vyprší přístupový token. API tokeny uživatele platí dál; zruší se podle části níže.

### Relace a API tokeny uživatelů

- Relace v prohlížeči ukončí uživatel v *Nastavení → Účet* tlačítkem *Odhlásit všechna zařízení*. Refresh tokeny se zneplatní hned, přístupový token doběhne nejvýš za 15 minut.
- API token zruší jeho vlastník v *Nastavení → API tokeny* tlačítkem *Zrušit* a vydá si nový. Integrace se starým tokenem dostane hned 401, dokud nedostane nový. Se zrušeným tokenem zaniknou i jednorázové odkazy na soubory, které MCP server přes něj vydal.
- Jednorázový odkaz na soubor platí 10 minut a jedno použití; výměnu nepotřebuje.

## Odchozí spojení

AI asistent volá poskytovatele modelů přes HTTPS na `api.anthropic.com`. Bez tohoto přístupu nejde uložit API klíč ani
volat model; zbytek aplikace funguje.

Ověření pečeti datové zprávy ISDS nebo podpisu v souboru PDF, P7M nebo P7S se ptá vydavatelů na
stav odvolání podpisového certifikátu a mezilehlých certifikátů nad ním: OCSP a CRL přes prosté
HTTP na URL, které certifikáty jmenují, s časovým limitem 10 s na požadavek. Přibalené certifikáty
jmenují tyto hostitele:

- PostSignum: `ocsp.postsignum.cz`, `crl.postsignum.cz`, `crl2.postsignum.cz`, `crl.postsignum.eu`;
  vyřazená hierarchie `www.postsignum.cz`, `www2.postsignum.cz`, `postsignum.ttc.cz`.
- I.CA: `ocsp.ica.cz`, `qcrldp1.ica.cz`, `qcrldp2.ica.cz`, `qcrldp3.ica.cz`.
- eIdentity: `ocsp.eidentity.cz`, `www.acaeid.cz`, `pub1.acaeid.cz`, `pub2.acaeid.cz`.

Bez tohoto odchozího přístupu je každý takový podpis neověřitelný.

## Reverzní proxy

Aplikace mluví prostým HTTP za proxy, která ukončuje TLS. Proxy přesměrovává HTTP na HTTPS, přeposílá původní `Host` a posílá `X-Forwarded-For` a `X-Forwarded-Proto`. `Strict-Transport-Security` nastavuje jen proxy, aplikace ho neposílá. Přijme tělo požadavku o velikosti 151 MB, tedy limit uploadu 150 MB s obálkou multipart, například `client_max_body_size 151m` v nginx. Vše, co dorazí na port, dorazí ke službě přes prosté HTTP; publikované porty Dockeru obcházejí `ufw` i `firewalld`, takže na proxy je omezí jen pravidlo `DOCKER-USER`.

## Sondy

- Sondy startup a liveness volají `/health/live`, readiness `/health/ready`. Sonda posílá `Host: localhost` nebo jiného hostitele z `AllowedHosts`; na jakéhokoli jiného odpoví filtr hostitelů 400.
- `/health/live` odpoví až po dokončení migrací při startu, takže sonda startup musí počkat i na nejpomalejší migraci.

## Více instancí

- EF Core drží při migraci zámek v databázi; instance startující zároveň na sebe počkají.
- První seed administrátora běží proti prázdné databázi s jednou instancí.
- Nahrané soubory potřebují úložiště sdílené všemi instancemi, například svazek `ReadWriteMany`, na `/var/lib/evilcase/files`.
- Limity požadavků se počítají na instanci.

## Telemetrie

Logy jdou vždy do konzole, mimo `Development` jako JSON. Logy a trasy se exportují přes OTLP, jen když je nastavené `OTEL_EXPORTER_OTLP_ENDPOINT`; každé nastavení exportéru pochází ze standardních proměnných `OTEL_*`. Požadavky na `/api/**` a `/mcp` mají trasu a každý jeden záznam logu; kontrola podpisu po uploadu má trasu od svého začátku. Název služby je `evilcase`; `deployment.environment.name` každého exportovaného logu a trasy nese prostředí ASP.NET Core a `host.name` kontejner nebo pod; konzole vypíše prostředí jednou při startu. Prohlížeč loguje jen do své konzole.

Pro Seq:

```
OTEL_EXPORTER_OTLP_ENDPOINT=https://<seq>/ingest/otlp
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_HEADERS=X-Seq-ApiKey=<key>
```

## Stack Compose

`docker-compose.yml` spouští aplikaci; proměnné drží `.env` vedle něj (gitignorovaný, klíče popisuje `.env.example`).

Databáze není součástí stacku: `EVILCASE_CONNECTION_STRING` míří na existující PostgreSQL verze 18 nebo novější. Schéma se migruje při startu, pokud do prostředí služby nepřibude `EvilBrains__EvilCase__Database__MigrateOnStartup=false`; samostatné nasazení pak použije idempotentní artefakt `database.sql`, který publikuje CI. Role v připojovacím řetězci musí smět `CREATE EXTENSION` kvůli `unaccent` a `pg_trgm` a `CREATE SCHEMA` kvůli schématu `history`.

Služba je publikovaná přes prosté HTTP pro reverzní proxy, která ukončuje TLS, a proto nastavuje `BehindReverseProxy=true` a `HttpsRedirection=false`. `EVILCASE_HOST` je veřejný název hostitele; stack nastaví `AllowedHosts` na něj a `localhost`. Port je publikovaný na všech rozhraních (`EVILCASE_PORT` vybere port hostitele) pro proxy na jiném stroji. `EVILCASE_PROXY_NETWORK` (povinné) je jediná položka `KnownProxyNetworks`: rozsah, ze kterého se proxy připojuje, například její adresa s `/32`. Přeposlané hlavičky z jakékoli jiné adresy se ignorují. Povinnosti proxy popisuje [Reverzní proxy](#reverzní-proxy).

`EVILCASE_ENVIRONMENT` je prostředí ASP.NET Core, bez nastavení `Production`. Stack stagingu nastaví `Staging` a na hostiteli Dockeru jiného stacku i vlastní `COMPOSE_PROJECT_NAME`, například `evilcase-staging`, jinak tamten stack nahradí. `Staging` se chová jako `Production` a v horní liště ukazuje svůj název. `Development` je jen pro lokální běhy: mapuje Scalar a dovolí EF Core logovat citlivá data.

Proměnné `OTEL_EXPORTER_OTLP_*` projdou do kontejneru.

Kontejneru aplikace stack odebírá všechny capabilities a zakazuje získání nových práv.

Bajty souborů leží na pojmenovaném svazku `files` připojeném na `/var/lib/evilcase/files`; cesta je v image pevná a nic v `.env` ji nenastavuje. Bez připojení soubory zaniknou s kontejnerem. Bajty souboru se nikdy nemažou, takže svazek jen roste.

```
cp .env.example .env   # pak doplňte rozsah proxy, připojovací řetězec, klíč JWT a šifrovací klíč
docker compose up -d
```

## Lokální stack aplikace

`docker-compose.local.yml` (název projektu `evilcase-local`) je vývojové dvojče nasazeného stacku:
image sestaví z repozitáře místo stažení a vedle něj spustí vlastní PostgreSQL. Celý příkaz je
`dotnet r run-docker` ze `src/`, bez `.env`, vývojového certifikátu i vlastní databáze.

Slouží člověku, který chce aplikaci spustit bez jakéhokoli nastavování. Ověření změny je skill
run-app, který o tomto stacku záměrně mlčí: jedna adresa, jedna databáze a jedno sestavení image na
změnu nejsou to, co ověření potřebuje.

```
docker compose -f deploy/docker-compose.local.yml up --build
```

Aplikace odpovídá na `http://localhost:8080` (`EVILCASE_PORT` vybere jiný port hostitele a čte se
i `deploy/.env` stacku výše) a seeduje `admin@evilcase.local` / `DevPassword123!`. Prosté HTTP
bez ničeho před aplikací, takže `HttpsRedirection` je vypnuté a `BehindReverseProxy` zůstává na
výchozí hodnotě.

Image je nasazovaný, konfigurace ne: běží jako `Development`, které mapuje Scalar na `/scalar`
a dovolí EF Core logovat citlivá data. Stack zapíná vzorová data a ladicí log `EvilBrains`. `EVILCASE_PORT` je jediná proměnná, kterou z toho `.env`
bere; proměnné `OTEL_*` k ní nedorazí, takže loguje jen do konzole.

Databáze nepublikuje žádný port: aplikace ji dosáhne přes síť compose a publikování by se střetlo
s vývojovým stackem níže. Stejně jako on je na jedno použití: pevné přihlašovací údaje a datový
adresář je `tmpfs`, takže žije v RAM a zaniká s kontejnerem.

## Lokální vývojová databáze

`docker-compose.dev.yml` je samostatný stack (název projektu `evilcase-dev`), který spouští PostgreSQL na `127.0.0.1:5432` s přihlašovacími údaji, na které už míří `appsettings.Development.json` hostu. Je pro vývoj, nikdy pro nasazení: heslo je konstanta a datový adresář je `tmpfs`, takže data žijí v RAM, `down` je smaže a další start znovu migruje a seeduje prázdnou databázi.

```
docker compose -f deploy/docker-compose.dev.yml up -d --wait
```

`--wait` se vrátí, až projde kontrola zdraví, takže host nemůže nastartovat dřív než databáze.

Profil `telemetry` přidá Aspire Dashboard jako lokálního příjemce OTLP, rozhraní na `http://localhost:18888`, OTLP na `127.0.0.1:4317` (gRPC) a `4318` (HTTP):

```
docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d --wait
```

Host do něj exportuje, když se spustí s `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`.
