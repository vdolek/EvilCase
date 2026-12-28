# ADR-0027: Aplikace se nasazuje jako jeden kontejnerový image za reverzní proxy; databáze stojí mimo stack

- **Stav:** Nahrazeno ADR-0064
- **Datum rozhodnutí:** 2026-08-01
- **Oblast:** Nasazení a provoz
- **Důvod:** doložený

## Kontext

API, MCP server i frontend obsluhuje jeden proces (ADR-0004), takže jednotkou nasazení může být
jeden image. Tajemství pro vývoj dřív držel Infisical; pro potřeby aplikace byl zbytečně velký
(PR #21). TLS ukončuje proxy před aplikací.

## Rozhodnutí

- Jeden vícefázový image z kořenového `Dockerfile`: Node sestaví frontendová aktiva, SDK
  publikuje `EvilCase.Host`, běh je ASP.NET na Alpine pod neprivilegovaným uživatelem na portu
  8080 s kontrolou zdraví na `/health/live`. Stack kontejneru odebírá všechny capabilities
  a zakazuje získání nových práv.
- Compose stack spouští jen aplikaci. Databáze do něj nepatří; connection string míří na
  existující PostgreSQL 18 nebo novější.
- Aplikace mluví prostým HTTP za reverzní proxy. Přeposlané hlavičky bere jen z nastaveného
  rozsahu proxy; přesměrování na HTTPS dělá proxy a `Strict-Transport-Security` posílá
  jen ona ([ADR-0056](../0056-bezpecnostni-hlavicky-a-jeden-origin.md)).
- Tajemství přicházejí jen z proměnných prostředí a repozitář žádné nenese. Development je
  navíc načte z `.env` do prostředí procesu.
- Bajty souborů leží na pojmenovaném svazku na cestě pevně dané v image (ADR-0011).
- Host je připravený na více instancí; manifesty orchestrátoru repozitář nenese.

## Zvažované alternativy

- **Infisical jako zdroj tajemství.** Pro potřeby aplikace zbytečně velký (PR #21); nepoužívaný
  projekt řešení odstranil PR #378.
- **`.env` jako další zdroj konfigurace.** Přebíjel proměnné prostředí, takže zastaralý lokální
  soubor mohl vyhrát nad tím, co předal kontejner (PR #24).
- **Běhový image na Debianu.** Měl 416 MB proti 304 MB na Alpine s ICU (PR #29).
- **Databáze ve stacku.** Proč do stacku nepatří, zdroje neuvádějí.

## Důsledky

- Nasazení potřebuje existující PostgreSQL a reverzní proxy s povinnostmi z `deploy/README.md`.
- Špatný rozsah proxy znamená, že aplikace vidí proxy jako klienta: uživatelé sdílejí jeden
  limit přihlášení.
- Alpine nenese ICU ani časové zóny. Image je doplňuje: bez ICU by české porovnávání bylo
  ordinální, bez zóny `Europe/Prague` host nenastartuje.
- Více instancí potřebuje sdílené úložiště souborů; limity požadavků se počítají na instanci.

## Zdroje

- PR #21, #24, #29, #378, #779, #791, #849
- [`Dockerfile`](../../../Dockerfile)
- [`deploy/README.md`](../../../deploy/README.md)
- [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml)
- [`.claude/rules/api.md`](../../../.claude/rules/api.md), oddíl Secrets and logging
- [SDD-001](../../sdd/sdd-001-architektura.md), oddíly Běhový model a Konfigurace
