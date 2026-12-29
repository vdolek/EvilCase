# EC-0041: Aplikace se nasazuje jako jeden image za reverzní proxy a po klonu běží s vývojovými hodnotami z repozitáře

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem

## Kontext

API, MCP server i frontend obsluhuje jeden proces (EC-0003), takže jednotkou nasazení může být
jeden image. TLS ukončuje proxy před aplikací. [EC-0022](superseded/EC-0022-jeden-image-za-reverzni-proxy.md)
dával vývojové hodnoty jen do `.env`, takže po klonu aplikaci nešlo spustit bez dalšího nastavení.

## Rozhodnutí

- Jeden vícefázový image z kořenového `Dockerfile`: Node sestaví frontendová aktiva, SDK
  publikuje `EvilCase.Host`, běh je ASP.NET na Alpine pod neprivilegovaným uživatelem na portu
  8080 s kontrolou zdraví na `/health/live`. Stack kontejneru odebírá všechny capabilities
  a zakazuje získání nových práv.
- Compose stack spouští jen aplikaci. Databáze do něj nepatří; connection string míří na
  existující PostgreSQL 18 nebo novější.
- Aplikace mluví prostým HTTP za reverzní proxy. Přeposlané hlavičky bere jen z nastaveného
  rozsahu proxy; přesměrování na HTTPS dělá proxy a `Strict-Transport-Security` posílá
  jen ona ([SHR-0018](shared/SHR-0018-bezpecnostni-hlavicky.md)).
- Tajemství nasazených prostředí přicházejí jen z proměnných prostředí; API klíč poskytovatele AI
  určuje [EC-0044](EC-0044-api-klic-ai-zasifrovany-v-databazi.md). Repozitář nese jen
  vývojové heslo databáze, klíče a administrátora v `appsettings.Development.json`, který se
  nepublikuje. Development navíc načte vlastní hodnoty z `.env`, které mají přednost.
- Nastavení hostu se ověřuje při startu; neplatná hodnota host zastaví a jmenuje klíč.
- Bajty souborů leží na pojmenovaném svazku na cestě pevně dané v image (EC-0010).
- Host je připravený na více instancí; manifesty orchestrátoru repozitář nenese.
- Host se v image předkompiluje ([SHR-0015](shared/SHR-0015-predkompilovany-image-dotnet.md)).
  `TieredPGO` zůstává zapnuté: na prvních požadavcích rozdíl naměřen nebyl.

## Zvažované alternativy

- **Vývojové hodnoty jen v `.env`.** Po klonu je musel doplnit vývojář nebo hook.
- **Infisical jako zdroj tajemství.** Pro potřeby aplikace zbytečně velký.
- **Běhový image na Debianu.** Měl 416 MB proti 304 MB na Alpine s ICU.
- **Bez předkompilace.** S 1 CPU trval restart nad migrovanou databází do `/health/ready` asi
  3,1 s místo 2,1 s a prvních šest požadavků asi 1,3 s místo 1,0 s.

## Důsledky

- Nasazení potřebuje existující PostgreSQL a reverzní proxy s povinnostmi z `deploy/README.md`.
- `dotnet r run` po klonu potřebuje jen vývojovou databázi.
- Špatný rozsah proxy znamená, že aplikace vidí proxy jako klienta: uživatelé sdílejí jeden
  limit přihlášení.
- Alpine nenese ICU ani časové zóny. Image je doplňuje.
- Více instancí potřebuje sdílené úložiště souborů; limity požadavků se počítají na instanci.
- Předkompilovaný image je větší: 490 MB místo 416 MB na disku, 152 MB místo 129 MB
  komprimovaně. Na 4 jádrech bez cache se sestaví asi za 155 s místo 115 s.
- Sestavení bez BuildKitu, které nenastaví `TARGETARCH`, selže.
- `wwwroot` Blazoru je s předkompilací i bez ní shodné.

## Zdroje

- [`Dockerfile`](../../Dockerfile)
- [`deploy/README.md`](../../deploy/README.md)
- [`appsettings.Development.json`](../../src/EvilCase.Host/appsettings.Development.json)
- [`.claude/rules/api.md`](../../.claude/rules/api.md), oddíl Secrets and logging
- [SDD-001](../sdd/sdd-001-architektura.md), oddíly Běhový model a Konfigurace
