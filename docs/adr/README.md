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
| [EC-0001](EC-0001-prvni-pouzitelny-zaklad.md) | První cíl je použitelný základ: jeden uživatel vede reálný spis ručně | Produkt a rozsah | 2026-08-04 | Platí |
| [EC-0002](EC-0002-domenovy-model.md) | Doménový model stojí na spisu, úkonu a souboru úkonu; id je UUIDv7 | Produkt a rozsah | 2026-08-10 | Platí |
| [EC-0003](EC-0003-jeden-proces-a-blazor-webassembly.md) | Jeden proces obsluhuje API, MCP i frontend | Architektura | 2026-08-01 | Platí |
| [EC-0004](EC-0004-vrstvy-a-kontraktni-dto.md) | Vrstvy drží projekty a test vrstvení; služby vracejí kontraktní DTO | Architektura | 2026-08-04 | Platí |
| [EC-0005](EC-0005-generovany-api-klient.md) | Typovaný API klient tvoří vlastní generátor ze zdrojů kontrolerů | Architektura | 2026-07-30 | Platí |
| [EC-0006](EC-0006-postgresql-pres-ef-core.md) | Stav drží PostgreSQL přes EF Core bez repozitářů; schéma migruje aplikace při startu | Data | 2026-08-01 | Platí |
| [EC-0007](EC-0007-vynucena-tenance.md) | Izolaci tenantů vynucuje filtr na čtení a kontrola na zápisu; účty vznikají jen seedem | Data | 2026-08-21 | Platí |
| [EC-0008](EC-0008-razitka-a-historie-v-databazi.md) | Razítka Created a Updated i historii změn píše databáze | Data | 2026-09-15 | Platí |
| [EC-0009](EC-0009-nativni-enumerace-postgresql.md) | Enumerace jsou v databázi nativní typy `enum` PostgreSQL | Data | 2026-12-17 | Platí |
| [EC-0010](EC-0010-soubory-na-disku-a-verze.md) | Bajty souborů leží na disku, bloby se nikdy nemažou a každý upload je verze | Data | 2026-10-29 | Platí |
| [EC-0011](EC-0011-soubory-jen-na-ukonech.md) | Soubor patří právě jednomu úkonu; spis soubory nemá | Data | 2026-11-28 | Platí |
| [EC-0012](EC-0012-export-dat-tenanta.md) | Data tenanta jdou ručně exportovat do ZIP ve vlastním verzovaném formátu | Data | 2026-10-30 | Platí |
| [EC-0013](EC-0013-konvence-rest-api.md) | REST API odpovídá Problem Details, cizí tenant je 404 a každý výpis stránkuje | API a integrace | 2026-08-10 | Platí |
| [EC-0014](EC-0014-api-tokeny-a-mcp-server.md) | Integrace a AI agenti se přihlašují osobním API tokenem; MCP server běží v témže procesu | API a integrace | 2026-10-30 | Platí |
| [EC-0015](EC-0015-vlastni-vzhled-bez-knihovny-komponent.md) | Vzhled: tokeny `ec-tokens.css` a primitiva `Ec` | Frontend a UI | 2026-09-17 | Platí |
| [EC-0016](EC-0016-knihovny-z-npm-typescript-a-nativni-css.md) | Sestavení .NET vygeneruje aktiva z npm vedle Blazoru a hlídá licence | Frontend a UI | 2026-11-05 | Platí |
| [EC-0017](EC-0017-desktop-primarni-mobil-plnohodnotny.md) | Desktop je primární, denně používané obrazovky jsou plnohodnotné i na mobilu; aplikace na ploše nemá režim offline | Frontend a UI | 2026-11-03 | Platí |
| [EC-0018](EC-0018-prihlaseni-cookie-a-rotujici-refresh-token.md) | Prohlížeč se přihlašuje HttpOnly cookie s JWT a rotujícím refresh tokenem | Bezpečnost a přihlášení | 2026-10-20 | Platí |
| [EC-0019](EC-0019-bezpecnostni-funkce-z-oficialnich-knihoven.md) | Použité bezpečnostní knihovny | Bezpečnost a přihlášení | 2026-10-27 | Platí |
| [EC-0020](EC-0020-overovani-podpisu-na-serveru.md) | Podpisy a pečetě ověřuje server jen proti přibaleným certifikátům | Bezpečnost a přihlášení | 2026-10-27 | Platí |
| [EC-0021](EC-0021-ci-je-jedina-plna-brana.md) | Vlastní analyzátory a nastavení sestavení | CI, verze a závislosti | 2026-08-07 | Platí |
| [EC-0023](EC-0023-prostredi-a-automaticke-nasazeni.md) | Staging načítá vzorová data | Nasazení a provoz | 2026-12-24 | Platí |
| [EC-0024](EC-0024-telemetrie-pres-opentelemetry.md) | Telemetrie pokrývá `/api/**`, `/mcp` a ověření podpisu | Telemetrie | 2026-12-25 | Platí |
| [EC-0030](EC-0030-sdd-a-adr.md) | SDD říká jak a ADR proč | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí |
| [EC-0032](EC-0032-zamek-prihlaseni-po-dvojici-e-mail-a-adresa.md) | Zámek přihlášení po dvojici e-mail a adresa a známá zařízení | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [EC-0033](EC-0033-pnpm-a-node-26.md) | Instalační skripty závislostí jsou vypnuté jmenovitě; CI a image čtou Node.js odtud | CI, verze a závislosti | 2026-12-26 | Platí |
| [EC-0034](EC-0034-testy-v-prohlizeci.md) | Testy v prohlížeči běží v Playwrightu proti produkčnímu sestavení | Testování a kvalita | 2026-12-26 | Platí |
| [EC-0035](EC-0035-co-se-loguje.md) | Co EvilCase přidává do záznamu požadavku | Telemetrie | 2026-12-26 | Platí |
| [EC-0036](EC-0036-komprese-odpovedi-api.md) | Z komprese je vyjmuté `/api/api-tokens` a `/mcp` | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [EC-0037](EC-0037-enumerace-jako-text.md) | Frontend čte enumeraci jen jako přesné jméno | Data | 2026-12-27 | Platí |
| [EC-0038](EC-0038-bezpecnostni-hlavicky-a-jeden-origin.md) | Výjimky CSP a jeden origin | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [EC-0039](EC-0039-ai-pracuje-v-hlavnim-checkoutu.md) | AI pracuje v hlavním checkoutu a ptá se vlastníka v konverzaci; delegace ani worktree nejsou povinné | Práce s AI | 2026-12-28 | Platí |
| [EC-0040](EC-0040-zmena-hesla-a-odhlaseni-vsude.md) | Uživatel si mění heslo v aplikaci a v nastavení se odhlásí ze všech zařízení | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [EC-0041](EC-0041-image-za-proxy-a-vyvojove-hodnoty.md) | Aplikace se nasazuje jako jeden image za reverzní proxy a po klonu běží s vývojovými hodnotami z repozitáře | Nasazení a provoz | 2026-12-28 | Platí |
| [EC-0042](EC-0042-okno-pro-necekanou-chybu.md) | Okno chyb staví jeden skript mimo Blazor | Frontend a UI | 2026-12-28 | Platí |
| [EC-0043](EC-0043-ai-vrstva-nad-microsoft-extensions-ai.md) | Model volá jen modul `EvilCase.Ai` přes Microsoft.Extensions.AI a oficiální SDK poskytovatele | Architektura | 2026-12-29 | Platí |
| [EC-0044](EC-0044-api-klic-ai-zasifrovany-v-databazi.md) | API klíč poskytovatele AI patří tenantovi a leží v databázi zašifrovaný klíčem nasazení | Bezpečnost a přihlášení | 2026-12-29 | Platí |
| [EC-0045](EC-0045-hash-hesla-v-tabulce-bez-historie.md) | Hash hesla leží ve vlastní tabulce bez historie | Bezpečnost a přihlášení | 2026-12-29 | Platí |
| [EC-0046](EC-0046-vlastni-vyber-data-a-casu.md) | Datum a čas se píšou a vybírají vlastním polem `EcPicker`, vždy v českém tvaru | Frontend a UI | 2026-12-29 | Platí |
| [EC-0047](EC-0047-vlastni-rozbalovaci-seznam.md) | Hodnota se ze seznamu vybírá vlastním `EcSelect`; každý spodní panel na mobilu zavře stažení dolů | Frontend a UI | 2026-12-29 | Platí |
| [EC-0048](EC-0048-ulozeny-text-verzi-souboru.md) | Text každé verze souboru je uložený v databázi, má vlastní verze a vzniká na pozadí z fronty v PostgreSQL | Data | 2027-01-02 | Platí |
| [EC-0049](EC-0049-testovani-ai.md) | AI se v CI testuje se skriptovaným modelem, kvalita se měří ručně skutečným | Testování a kvalita | 2027-01-02 | Platí |
| [EC-0050](EC-0050-prepis-modelem.md) | PDF a obrázky přepisuje model po stranách, výchozí je silný; strany pro něj připravuje PdfPig a Magick.NET | Data | 2027-01-02 | Platí |
| [EC-0051](EC-0051-ochrana-pred-pokyny-pro-ai.md) | Před pokyny pro AI v dokumentech chrání vrstvy; model, který dokument čte, nemá nástroje, a podezřelý text nese značku | Bezpečnost a přihlášení | 2027-01-02 | Platí |

### Zrušená a nahrazená

| ADR | Rozhodnutí | Oblast | Datum | Stav |
| --- | --- | --- | --- | --- |
| [EC-0022](superseded/EC-0022-jeden-image-za-reverzni-proxy.md) | Aplikace se nasazuje jako jeden kontejnerový image za reverzní proxy; databáze stojí mimo stack | Nasazení a provoz | 2026-08-01 | Nahrazeno EC-0041 |
| [EC-0025](superseded/EC-0025-instrukce-pro-ai.md) | Instrukce pro AI jsou krátké, načítají se podle oblasti a jejich délku hlídá CI | Práce s AI | 2026-08-04 | Nahrazeno SHR-0019 |
| [EC-0026](superseded/EC-0026-delegace-do-subagentu-ve-worktree.md) | Hlavní vlákno orchestruje; každou změnu repozitáře dělá subagent ve vlastním worktree | Práce s AI | 2026-08-07 | Nahrazeno EC-0039 |
| [EC-0027](superseded/EC-0027-pipeline-pojmenovanych-agentu.md) | Slice prochází agenty architect, coder a reviewer s připnutými modely; malá změna jde rychlou cestou | Práce s AI | 2026-10-30 | Zrušeno ([EC-0031](superseded/EC-0031-zruseni-vize-smycky-a-agentu.md)) |
| [EC-0028](superseded/EC-0028-otazky-vlastnikovi-v-konverzaci.md) | Nejasnost je otázka vlastníkovi v konverzaci, ne issue; dotčený úkol čeká na odpověď | Práce s AI | 2026-10-30 | Nahrazeno EC-0039 |
| [EC-0029](superseded/EC-0029-produktova-smycka.md) | Produktová smyčka staví vizi po jednom slice z issues označených loop | Práce s AI | 2026-08-25 | Zrušeno ([EC-0031](superseded/EC-0031-zruseni-vize-smycky-a-agentu.md)) |
| [EC-0031](superseded/EC-0031-zruseni-vize-smycky-a-agentu.md) | Vize, produktová smyčka a pojmenovaní agenti se ruší; práci zadává vlastník přímo | Práce s AI | 2026-12-26 | Zrušeno |
