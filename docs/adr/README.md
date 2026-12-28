# ADR — záznamy rozhodnutí

ADR (architecture decision record) zapisuje jedno významné rozhodnutí: co platí, proč a z čeho se
vybíralo. Co už říká jiný dokument nebo pravidlo, neopisuje a odkazuje na to.

## Pravidla

- Významné je rozhodnutí, které určuje tvar aplikace nebo způsob práce a jehož změna by se dotkla
  víc míst než jednoho souboru.
- Nové nebo změněné významné rozhodnutí má ADR ve stejném pull requestu jako změna sama.
- ADR vzniká ze šablony [0000-sablona.md](0000-sablona.md) a píše se česky.
- Vlastní ADR je `ZKR-NNNN-slug.md`, kde `ZKR` je zkratka repozitáře a slug je bez diakritiky.
  Číslo se píše s pomlčkou.
- Čísla jdou od 0001 v jedné řadě pro platná i zrušená ADR. Číslo se nemění a znovu nepoužívá.
- Změněné rozhodnutí je nové ADR a původní dostane stav `Nahrazeno ZKR-NNNN`. Rozhodnutí, které
  přestalo platit bez náhrady, dostane stav `Zrušeno`. Upřesnění, které rozhodnutí nemění, se zapíše
  do stávajícího ADR.
- Nahrazené nebo zrušené ADR se přesune do `superseded/`. Mění se v něm jen stav v hlavičce a odkazy.
  V rejstříku stojí v oddílu `Zrušená a nahrazená` pod platnými.
- Platné ADR říká jen to, co platí. Co bylo zrušeno nebo rozhodnuto jinak, v něm zůstane jednou větou
  ve *Zvažovaných alternativách*.
- Když nové ADR nahradí jen část staršího, dotčený bod se ze staršího odstraní.
- ADR říká jen to, co je známé. Co známé není, tak označí.
- Vlastní ADR mluví jen o tomto repozitáři. ADR neobsahuje osobní údaje ani tajemství, příklady jsou
  smyšlené.

## Společná ADR

- Složka [shared/](shared/README.md) drží společná ADR `SHR-NNNN-slug.md` s vlastní řadou čísel;
  nahrazená a zrušená jsou v `shared/superseded/`.
- Mění se jen ve společném základu. Kopie se needituje.
- Společné ADR má pod nadpisem poznámku, že se needituje, a pole **Platí pro** se štítky.
- Repozitář s kopií má v `tags.json` štítky, které odebírá, a dostává každé společné ADR, které má
  aspoň jeden z nich.

## Pole

- **Datum rozhodnutí** je den, kdy rozhodnutí vstoupilo do větve `master`.
- **Oblast** je jedna z oblastí níže.
- **Důvod** říká, odkud je důvod rozhodnutí:
  - `doložený`: je zapsaný ve zdrojích ADR;
  - `potvrzený vlastníkem`: řekl ho nebo potvrdil vlastník a v repozitáři jinde není;
  - `odvozený`: nikde zapsaný není. ADR ho odvozuje z kódu a souvislostí a označuje to.

## Oblasti

Oblast určuje téma rozhodnutí, ne místo, kde se projeví:

- Produkt a rozsah: k čemu aplikace je a co nedělá
- Architektura: vrstvy, procesy, stack
- Data: schéma, úložiště, enumerace, export
- API a integrace: smlouva API, vnější zdroje
- Frontend a UI: vzhled, ovládání, podporované prohlížeče, hlášení chyb
- Bezpečnost a přihlášení: přihlášení, hlavičky, vyhledávače, tajemství, výměna klíčů, zranitelnosti
- Testování a kvalita: rozsah testů, styl kódu, lint
- CI, verze a závislosti: brána CI, oprávnění workflow, číslování a publikace image, balíčky
- Nasazení a provoz: image, proxy, prostředí, dohled
- Telemetrie: logy a trasy
- Práce s AI: pull requesty, review, štítky, plán, kresba, snímky, instrukce
- Dokumentace a pravidla repozitáře: ADR, jazyk, veřejnost repozitáře

## Rejstřík

| ADR | Rozhodnutí | Oblast | Datum | Stav |
| --- | --- | --- | --- | --- |
| [0001](0001-prvni-pouzitelny-zaklad.md) | První cíl je použitelný základ: jeden uživatel vede reálný spis ručně | Produkt a rozsah | 2026-08-04 | Platí |
| [0002](0002-verejny-repozitar-bez-licence-a-realnych-dat.md) | Repozitář je veřejný ke čtení, bez licence k užití a bez reálných dat | Dokumentace a pravidla repozitáře | 2026-08-01 | Platí |
| [0003](0003-domenovy-model.md) | Doménový model stojí na spisu, úkonu a souboru úkonu; id je UUIDv7 | Produkt a rozsah | 2026-08-10 | Platí |
| [0004](0004-jeden-proces-a-blazor-webassembly.md) | Jeden proces obsluhuje API, MCP i frontend v Blazor WebAssembly | Architektura | 2026-08-01 | Platí |
| [0005](0005-vrstvy-a-kontraktni-dto.md) | Vrstvy drží projekty a test vrstvení; služby vracejí kontraktní DTO | Architektura | 2026-08-04 | Platí |
| [0006](0006-generovany-api-klient.md) | Typovaný API klient se generuje ze zdrojů kontrolerů | Architektura | 2026-07-30 | Platí |
| [0007](0007-postgresql-pres-ef-core.md) | Stav drží PostgreSQL přes EF Core bez repozitářů; schéma migruje aplikace při startu | Data | 2026-08-01 | Platí |
| [0008](0008-vynucena-tenance.md) | Izolaci tenantů vynucuje filtr na čtení a kontrola na zápisu; účty vznikají jen seedem | Data | 2026-08-21 | Platí |
| [0009](0009-razitka-a-historie-v-databazi.md) | Razítka Created a Updated i historii změn píše databáze | Data | 2026-09-15 | Platí |
| [0010](0010-nativni-enumerace-postgresql.md) | Enumerace jsou v databázi nativní typy `enum` PostgreSQL | Data | 2026-12-17 | Platí |
| [0011](0011-soubory-na-disku-a-verze.md) | Bajty souborů leží na disku, bloby se nikdy nemažou a každý upload je verze | Data | 2026-10-29 | Platí |
| [0012](0012-soubory-jen-na-ukonech.md) | Soubor patří právě jednomu úkonu; spis soubory nemá | Data | 2026-11-28 | Platí |
| [0013](0013-export-dat-tenanta.md) | Data tenanta jdou ručně exportovat do ZIP ve vlastním verzovaném formátu | Data | 2026-10-30 | Platí |
| [0014](0014-konvence-rest-api.md) | REST API odpovídá Problem Details, cizí tenant je 404 a každý výpis stránkuje | API a integrace | 2026-08-10 | Platí |
| [0015](0015-api-tokeny-a-mcp-server.md) | Integrace a AI agenti se přihlašují osobním API tokenem; MCP server běží v témže procesu | API a integrace | 2026-10-30 | Platí |
| [0016](0016-vlastni-vzhled-bez-knihovny-komponent.md) | Vzhled stojí na vlastních tokenech a primitivech Ec, bez knihovny komponent | Frontend a UI | 2026-09-17 | Platí |
| [0017](0017-knihovny-z-npm-typescript-a-nativni-css.md) | Knihovny prohlížeče instaluje npm při sestavení; vlastní skripty jsou TypeScript a styly nativní CSS | Frontend a UI | 2026-11-05 | Platí |
| [0018](0018-desktop-primarni-mobil-plnohodnotny.md) | Desktop je primární, denně používané obrazovky jsou plnohodnotné i na mobilu; aplikace na ploše nemá režim offline | Frontend a UI | 2026-11-03 | Platí |
| [0019](0019-prihlaseni-cookie-a-rotujici-refresh-token.md) | Prohlížeč se přihlašuje HttpOnly cookie s JWT a rotujícím refresh tokenem | Bezpečnost a přihlášení | 2026-10-20 | Platí |
| [0020](0020-bezpecnostni-funkce-z-oficialnich-knihoven.md) | Bezpečnostní funkce stojí na oficiálních knihovnách; vlastní kryptografie se nepíše | Bezpečnost a přihlášení | 2026-10-27 | Platí |
| [0021](0021-overovani-podpisu-na-serveru.md) | Podpisy a pečetě ověřuje server jen proti přibaleným certifikátům | Bezpečnost a přihlášení | 2026-10-27 | Platí |
| [0022](0022-rozsah-testu.md) | Test hlídá jen architekturu, bezpečnostní hranici, netriviální logiku, chování databáze a opravenou chybu | Testování a kvalita | 2026-10-30 | Platí |
| [0023](0023-citelny-kod-pred-defenzivou.md) | Čitelný kód má přednost před vyčerpávající korektností a defenzivou | Testování a kvalita | 2026-08-06 | Platí |
| [0024](0024-ci-je-jedina-plna-brana.md) | Plnou bránou je CI na GitHubu; sestavení bere nálezy analyzátorů a formátu jako chyby | CI, verze a závislosti | 2026-08-07 | Platí |
| [0025](0025-verze-z-tagu-vydani.md) | Verzi určuje tag vydání; sestavení z masteru je edge | CI, verze a závislosti | 2026-12-25 | Platí |
| [0026](0026-aktualizace-zavislosti.md) | Závislosti aktualizuje Dependabot týdně: minor a patch ve skupině, major zvlášť | CI, verze a závislosti | 2026-12-14 | Platí |
| [0027](0027-jeden-image-za-reverzni-proxy.md) | Aplikace se nasazuje jako jeden kontejnerový image za reverzní proxy; databáze stojí mimo stack | Nasazení a provoz | 2026-08-01 | Nahrazeno ADR-0064 |
| [0028](0028-prostredi-a-automaticke-nasazeni.md) | Master se nasazuje na staging jako edge, vydání do produkce; nasazení spouští publikace image | Nasazení a provoz | 2026-12-24 | Platí |
| [0029](0029-telemetrie-pres-opentelemetry.md) | Telemetrie jde přes OpenTelemetry a OTLP a nese identifikátory, ne obsah | Telemetrie | 2026-12-25 | Platí |
| [0030](0030-instrukce-pro-ai.md) | Instrukce pro AI jsou krátké, načítají se podle oblasti a jejich délku hlídá CI | Práce s AI | 2026-08-04 | Nahrazeno ADR-0060 |
| [0031](0031-chranene-soubory-meni-jen-vlastnik.md) | CLAUDE.md a .claude/** mění jen vlastník; SDD mění agent se změnou chování | Práce s AI | 2026-12-16 | Platí |
| [0032](0032-delegace-do-subagentu-ve-worktree.md) | Hlavní vlákno orchestruje; každou změnu repozitáře dělá subagent ve vlastním worktree | Práce s AI | 2026-08-07 | Nahrazeno ADR-0058 |
| [0033](0033-pipeline-pojmenovanych-agentu.md) | Slice prochází agenty architect, coder a reviewer s připnutými modely; malá změna jde rychlou cestou | Práce s AI | 2026-10-30 | Zrušeno ([ADR-0042](0042-zruseni-vize-smycky-a-agentu.md)) |
| [0034](0034-code-review-pred-predanim.md) | Pull request měnící chování jde vlastníkovi až po jednom code review s opravenými nálezy | Práce s AI | 2026-10-21 | Platí |
| [0035](0035-agent-nemerguje-stav-nesou-stitky.md) | Agent nikdy nemerguje ani neuzavírá konverzace; stav pull requestu nesou štítky | Práce s AI | 2026-10-27 | Platí |
| [0036](0036-otazky-vlastnikovi-v-konverzaci.md) | Nejasnost je otázka vlastníkovi v konverzaci, ne issue; dotčený úkol čeká na odpověď | Práce s AI | 2026-10-30 | Nahrazeno ADR-0059 |
| [0037](0037-produktova-smycka.md) | Produktová smyčka staví vizi po jednom slice z issues označených loop | Práce s AI | 2026-08-25 | Zrušeno ([ADR-0042](0042-zruseni-vize-smycky-a-agentu.md)) |
| [0038](0038-sdd-a-adr.md) | SDD říká jak a ADR proč | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí |
| [0039](0039-jazyk-a-styl-textu.md) | Dokumentace je česky, kód a historie gitu anglicky, texty na GitHubu anglicky i česky; text říká jen to, co platí | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí |
| [0040](0040-prace-pres-pull-requesty.md) | Každá změna jde přes pull request z větve: jedno téma, commit po logických celcích | Práce s AI | 2026-08-04 | Platí |
| [0041](0041-navrh-predem-navazujici-pr-a-opravy-v-commitech.md) | Návrh se schvaluje předem, velká změna jde navazujícími pull requesty a opravy z review patří do původních commitů | Práce s AI | 2026-12-26 | Platí |
| [0042](0042-zruseni-vize-smycky-a-agentu.md) | Vize, produktová smyčka a pojmenovaní agenti se ruší; práci zadává vlastník přímo | Práce s AI | 2026-12-26 | Platí |
| [0043](0043-bezna-zavislost-a-pomocna-metoda.md) | Udržovanou a široce používanou závislost smí agent přidat sám; pomocná metoda smí mít jedno místo volání | Práce s AI | 2026-12-26 | Platí |
| [0044](0044-akce-na-commit-a-tydenni-edge.md) | Akce v CI jsou připnuté na commit, `edge` se týdně sestaví znovu a vydání nečte sdílenou cache | CI, verze a závislosti | 2026-12-26 | Platí |
| [0045](0045-zamek-prihlaseni-po-dvojici-e-mail-a-adresa.md) | Zámek přihlášení po dvojici e-mail a adresa a známá zařízení | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [0046](0046-pnpm-a-node-26.md) | Balíčky frontendu instaluje pnpm a sestavení běží na Node.js 26 | CI, verze a závislosti | 2026-12-26 | Platí |
| [0047](0047-testy-v-prohlizeci.md) | Testy v prohlížeči běží v Playwrightu proti produkčnímu sestavení | Testování a kvalita | 2026-12-26 | Platí |
| [0048](0048-co-se-loguje.md) | Loguje se jeden záznam na požadavek API a výsledky, spany nesou jména bez obsahu | Telemetrie | 2026-12-26 | Platí |
| [0049](0049-hlidani-zranitelnosti-na-githubu.md) | Zranitelnosti a tajemství hlídají služby GitHubu | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0050](0050-vymena-klicu-jen-pri-uniku-nebo-vyprseni.md) | Klíče a tokeny se mění jen při podezření na únik nebo při vypršení | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0051](0051-podporovane-prohlizece.md) | Podporují se poslední verze Chrome, Edge a Safari; přístupnost ani výkon se neřeší | Frontend a UI | 2026-12-27 | Platí |
| [0052](0052-dohled-a-navrat-verze-se-neresi.md) | Dohled, upozorňování a návrat ke starší verzi po migraci databáze se zatím neřeší | Nasazení a provoz | 2026-12-27 | Platí |
| [0053](0053-predkompilovany-server.md) | Server v image je předkompilovaný (ReadyToRun) pro platformu image | Nasazení a provoz | 2026-12-27 | Platí |
| [0054](0054-komprese-odpovedi-api.md) | Odpovědi API se komprimují; odpověď s tajemstvím ne | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0055](0055-enumerace-jako-text.md) | Enumerace se ukládají a posílají jako text a kód nezávisí na číslech členů | Data | 2026-12-27 | Platí |
| [0056](0056-bezpecnostni-hlavicky-a-jeden-origin.md) | Aplikace slouží jen vlastnímu originu a posílá co nejpřísnější sadu bezpečnostních hlaviček | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0057](0057-prohlizec-pro-ai.md) | AI zkouší v prohlížeči přes rozšíření Claude in Chrome | Práce s AI | 2026-12-28 | Platí |
| [0058](0058-ai-pracuje-v-hlavnim-checkoutu.md) | AI pracuje v hlavním checkoutu jako každá jiná session; delegace ani worktree nejsou povinné | Práce s AI | 2026-12-28 | Platí |
| [0059](0059-otazky-vlastnikovi-jen-v-konverzaci.md) | Otázka vlastníkovi jde do konverzace, ne do issue; dotčený úkol čeká na odpověď | Práce s AI | 2026-12-28 | Platí |
| [0060](0060-instrukce-pro-ai-strop-na-soubor.md) | Instrukce pro AI jsou krátké, načítají se podle oblasti a CI hlídá délku jednoho souboru | Práce s AI | 2026-12-27 | Platí |
| [0061](0061-zmena-hesla-a-odhlaseni-vsude.md) | Uživatel si mění heslo v aplikaci a v nastavení se odhlásí ze všech zařízení | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0062](0062-lint-a-format-typescriptu.md) | Vlastní TypeScript kontroluje ESLint a Prettier, i v CI | Testování a kvalita | 2026-12-28 | Platí |
| [0063](0063-presne-verze-balicku-npm.md) | Balíčky npm mají přesné verze | CI, verze a závislosti | 2026-12-28 | Platí |
| [0064](0064-image-za-proxy-a-vyvojove-hodnoty.md) | Aplikace se nasazuje jako jeden image za reverzní proxy a po klonu běží s vývojovými hodnotami z repozitáře | Nasazení a provoz | 2026-12-28 | Platí |
| [0065](0065-zakaz-indexovani.md) | Aplikace zakazuje indexování všem vyhledávačům | Bezpečnost a přihlášení | 2026-12-28 | Platí |
| [0066](0066-snimky-pred-a-po-na-konci-popisu.md) | Popis pull requestu končí tabulkou snímků před změnou a po ní | Práce s AI | 2026-12-28 | Platí |
| [0067](0067-okno-pro-necekanou-chybu.md) | Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování | Frontend a UI | 2026-12-28 | Platí |
| [0068](0068-token-nasazeni-v-prostredi.md) | Token nasazení je secret prostředí `docker-home`, které smí použít jen větev `master` | Bezpečnost a přihlášení | 2026-12-28 | Platí |
| [0069](0069-pripnute-zakladni-image.md) | Základní image jsou připnuté na tag a digest; obojí posouvá Dependabot | CI, verze a závislosti | 2026-12-28 | Platí |
