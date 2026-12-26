# ADR — záznamy rozhodnutí

ADR (architecture decision record) zaznamenává jedno významné rozhodnutí, které dnes platí, a jeho
důvod. [Vize](../product/vision.md) říká co, [SDD](../sdd/README.md) jak, ADR proč; na vizi, SDD a
kód ADR odkazuje a neopisuje je.

## Pravidla

- Nové nebo změněné významné rozhodnutí nese své ADR ve stejném pull requestu
  ([CLAUDE.md](../../CLAUDE.md)).
- Významné je rozhodnutí, které určuje tvar aplikace nebo způsob práce a jehož změna by se dotkla
  víc než jednoho souboru.
- ADR vzniká ze šablony [0000-sablona.md](0000-sablona.md) a píše se česky.
- Soubor je `NNNN-slug.md`, slug bez diakritiky. Číslo se nikdy nepoužije znovu.
- Změněné rozhodnutí je nové ADR; původní dostane stav `Nahrazeno ADR-NNNN`. Zrušené rozhodnutí
  dostane stav `Zrušeno`. Rejstřík uvádí u takového ADR stav v závorce za názvem.
- Datum rozhodnutí je den, kdy rozhodnutí vstoupilo do větve `master`.
- Zdroje jsou jen commity, pull requesty, issues a soubory tohoto repozitáře.
- Repozitář je veřejný: žádné osobní údaje ani reálný obsah spisů, příklady jsou syntetické.

## Důvod

Pole **Důvod** říká, odkud důvod rozhodnutí pochází:

- **doložený** — důvod je zapsaný ve zdrojích ADR.
- **potvrzený vlastníkem** — důvod sdělil vlastník a v repozitáři zapsaný není.
- **odvozený** — zdroje důvod neuvádějí; je odvozený z kódu a souvislostí a text to říká.

## Oblasti

- Produkt a rozsah
- Architektura
- Data
- API a integrace
- Frontend a UI
- Bezpečnost a přihlášení
- Testování a kvalita
- CI, verze a závislosti
- Nasazení a provoz
- Telemetrie
- Práce s AI
- Dokumentace a pravidla repozitáře

## Rejstřík

| ADR | Rozhodnutí | Oblast | Datum | Důvod |
| --- | --- | --- | --- | --- |
| [0001](0001-prvni-pouzitelny-zaklad.md) | První cíl je použitelný základ: jeden uživatel vede reálný spis ručně | Produkt a rozsah | 2026-08-04 | doložený |
| [0002](0002-verejny-repozitar-bez-licence-a-realnych-dat.md) | Repozitář je veřejný ke čtení, bez licence k užití a bez reálných dat | Produkt a rozsah | 2026-08-01 | doložený |
| [0003](0003-domenovy-model.md) | Doménový model stojí na spisu, úkonu a souboru úkonu; id je UUIDv7 | Produkt a rozsah | 2026-08-10 | potvrzený vlastníkem |
| [0004](0004-jeden-proces-a-blazor-webassembly.md) | Jeden proces obsluhuje API, MCP i frontend v Blazor WebAssembly | Architektura | 2026-08-01 | doložený |
| [0005](0005-vrstvy-a-kontraktni-dto.md) | Vrstvy drží projekty a test vrstvení; služby vracejí kontraktní DTO | Architektura | 2026-08-04 | doložený |
| [0006](0006-generovany-api-klient.md) | Typovaný API klient se generuje ze zdrojů kontrolerů | Architektura | 2026-07-30 | doložený |
| [0007](0007-postgresql-pres-ef-core.md) | Stav drží PostgreSQL přes EF Core bez repozitářů; schéma migruje aplikace při startu | Data | 2026-08-01 | doložený |
| [0008](0008-vynucena-tenance.md) | Izolaci tenantů vynucuje filtr na čtení a kontrola na zápisu; účty vznikají jen seedem | Data | 2026-08-21 | doložený |
| [0009](0009-razitka-a-historie-v-databazi.md) | Razítka Created a Updated i historii změn píše databáze | Data | 2026-09-15 | doložený |
| [0010](0010-nativni-vycty-postgresql.md) | Výčty jsou v databázi nativní výčtové typy PostgreSQL | Data | 2026-12-17 | doložený |
| [0011](0011-soubory-na-disku-a-verze.md) | Bajty souborů leží na disku, bloby se nikdy nemažou a každý upload je verze | Data | 2026-10-29 | potvrzený vlastníkem |
| [0012](0012-soubory-jen-na-ukonech.md) | Soubor patří právě jednomu úkonu; spis soubory nemá | Data | 2026-11-28 | potvrzený vlastníkem |
| [0013](0013-export-dat-tenanta.md) | Data tenanta jdou ručně exportovat do ZIP ve vlastním verzovaném formátu | Data | 2026-10-30 | doložený |
| [0014](0014-konvence-rest-api.md) | REST API odpovídá Problem Details, cizí tenant je 404 a každý výpis stránkuje | API a integrace | 2026-08-10 | doložený |
| [0015](0015-api-tokeny-a-mcp-server.md) | Integrace a AI agenti se přihlašují osobním API tokenem; MCP server běží v témže procesu | API a integrace | 2026-10-30 | potvrzený vlastníkem |
| [0016](0016-vlastni-vzhled-bez-knihovny-komponent.md) | Vzhled stojí na vlastních tokenech a primitivech Ec, bez knihovny komponent | Frontend a UI | 2026-09-17 | potvrzený vlastníkem |
| [0017](0017-knihovny-z-npm-typescript-a-nativni-css.md) | Knihovny prohlížeče instaluje npm při sestavení; vlastní skripty jsou TypeScript a styly nativní CSS | Frontend a UI | 2026-11-05 | potvrzený vlastníkem |
| [0018](0018-desktop-primarni-mobil-plnohodnotny.md) | Desktop je primární, denně používané obrazovky jsou plnohodnotné i na mobilu; aplikace na ploše nemá režim offline | Frontend a UI | 2026-11-03 | potvrzený vlastníkem |
| [0019](0019-prihlaseni-cookie-a-rotujici-refresh-token.md) | Prohlížeč se přihlašuje HttpOnly cookie s JWT a rotujícím refresh tokenem | Bezpečnost a přihlášení | 2026-10-20 | doložený |
| [0020](0020-bezpecnostni-funkce-z-oficialnich-knihoven.md) | Bezpečnostní funkce stojí na oficiálních knihovnách; vlastní kryptografie se nepíše | Bezpečnost a přihlášení | 2026-10-27 | potvrzený vlastníkem |
| [0021](0021-overovani-podpisu-na-serveru.md) | Podpisy a pečetě ověřuje server jen proti přibaleným certifikátům | Bezpečnost a přihlášení | 2026-10-27 | doložený |
| [0022](0022-rozsah-testu.md) | Test hlídá jen architekturu, bezpečnostní hranici, netriviální logiku, chování databáze a opravenou chybu | Testování a kvalita | 2026-10-30 | potvrzený vlastníkem |
| [0023](0023-citelny-kod-pred-defenzivou.md) | Čitelný kód má přednost před vyčerpávající korektností a defenzivou | Testování a kvalita | 2026-08-06 | potvrzený vlastníkem |
| [0024](0024-ci-je-jedina-plna-brana.md) | Plnou bránou je CI na GitHubu; sestavení bere nálezy analyzátorů a formátu jako chyby | CI, verze a závislosti | 2026-08-07 | doložený |
| [0025](0025-verze-z-tagu-vydani.md) | Verzi určuje tag vydání; sestavení z masteru je edge | CI, verze a závislosti | 2026-12-25 | doložený |
| [0026](0026-aktualizace-zavislosti.md) | Závislosti aktualizuje Dependabot týdně: minor a patch ve skupině, major zvlášť | CI, verze a závislosti | 2026-12-14 | potvrzený vlastníkem |
| [0027](0027-jeden-image-za-reverzni-proxy.md) | Aplikace se nasazuje jako jeden kontejnerový image za reverzní proxy; databáze stojí mimo stack | Nasazení a provoz | 2026-08-01 | doložený |
| [0028](0028-prostredi-a-automaticke-nasazeni.md) | Master se nasazuje na staging jako edge, vydání do produkce; nasazení spouští publikace image | Nasazení a provoz | 2026-12-24 | potvrzený vlastníkem |
| [0029](0029-telemetrie-pres-opentelemetry.md) | Telemetrie jde přes OpenTelemetry a OTLP a nese identifikátory, ne obsah | Telemetrie | 2026-12-25 | potvrzený vlastníkem |
| [0030](0030-instrukce-pro-ai.md) | Instrukce pro AI jsou krátké, načítají se podle oblasti a jejich délku hlídá CI | Práce s AI | 2026-08-04 | doložený |
| [0031](0031-chranene-soubory-meni-jen-vlastnik.md) | CLAUDE.md, .claude/** a vizi mění jen vlastník; SDD mění agent se změnou chování | Práce s AI | 2026-12-16 | potvrzený vlastníkem |
| [0032](0032-delegace-do-subagentu-ve-worktree.md) | Hlavní vlákno orchestruje; každou změnu repozitáře dělá subagent ve vlastním worktree | Práce s AI | 2026-08-07 | doložený |
| [0033](0033-pipeline-pojmenovanych-agentu.md) | Slice prochází agenty architect, coder a reviewer s připnutými modely; malá změna jde rychlou cestou (zrušeno) | Práce s AI | 2026-10-30 | doložený |
| [0034](0034-code-review-pred-predanim.md) | Pull request měnící chování jde vlastníkovi až po jednom code review s opravenými nálezy | Práce s AI | 2026-10-21 | potvrzený vlastníkem |
| [0035](0035-agent-nemerguje-stav-nesou-stitky.md) | Agent nikdy nemerguje ani neuzavírá konverzace; stav pull requestu nesou štítky | Práce s AI | 2026-10-27 | potvrzený vlastníkem |
| [0036](0036-otazky-vlastnikovi-v-konverzaci.md) | Nejasnost je otázka vlastníkovi v konverzaci, ne issue; dotčený úkol čeká na odpověď | Práce s AI | 2026-10-30 | potvrzený vlastníkem |
| [0037](0037-produktova-smycka.md) | Produktová smyčka staví vizi po jednom slice z issues označených loop (zrušeno) | Práce s AI | 2026-08-25 | doložený |
| [0038](0038-vize-sdd-a-adr.md) | Vize říká co, SDD jak a ADR proč | Dokumentace a pravidla repozitáře | 2026-12-26 | odvozený |
| [0039](0039-jazyk-a-styl-textu.md) | Dokumentace je česky, kód a historie gitu anglicky, texty na GitHubu anglicky i česky; text říká jen to, co platí | Dokumentace a pravidla repozitáře | 2026-12-26 | potvrzený vlastníkem |
| [0040](0040-prace-pres-pull-requesty.md) | Každá změna jde přes pull request z větve: jedno téma, commit po logických celcích | Dokumentace a pravidla repozitáře | 2026-08-04 | doložený |
| [0041](0041-navrh-predem-navazujici-pr-a-opravy-v-commitech.md) | Návrh se schvaluje předem, velká změna jde navazujícími pull requesty a opravy z review patří do původních commitů | Práce s AI | 2026-12-26 | odvozený |
| [0042](0042-zruseni-vize-smycky-a-agentu.md) | Vize, produktová smyčka a pojmenovaní agenti se ruší; práci zadává vlastník přímo | Práce s AI | 2026-12-26 | potvrzený vlastníkem |
