# SDD-005 — API konvence

- **Stav:** platí
- **Související SDD:** [004](sdd-004-validace-a-chyby.md), [006](sdd-006-tenance-a-ucty.md),
  [016](sdd-016-navigace-a-vzhled.md), [023](sdd-023-mcp-server.md)

## Rozsah

Tvary API a klienta.

## Popis

### Tvar API

- Kontrolery jsou jediný zdroj pravdy; klient se generuje z jejich zdrojů; DTOs žijí
  v `EvilCase.Api.Contract`.
- Jeden proces, API pod `/api/**`, MCP server na `/mcp` (SDD-023), same-origin, bez CORS.
  Neznámá cesta pod `/api` je 404 jako Problem Details, nikdy `index.html` frontendu.
- Každá odpověď pod `/api`, i chybová, nese `Cache-Control: no-store`.
- JSON a Problem Details pod `/api` se komprimují Brotli nebo gzipem, i přes HTTPS
  ([SHR-0029](../adr/shared/SHR-0029-komprese-odpovedi-api.md),
  [EC-0036](../adr/EC-0036-komprese-odpovedi-api.md)). Obsah souborů a archivy se nekomprimují.
- Odpověď nesoucí tajemství se nekomprimuje: `/api/api-tokens`. `/mcp` se nekomprimuje vůbec.
  Nový endpoint s tajemstvím v těle odpovědi se z komprese vyjímá.
- Business služba vrací kontraktní DTO; žádná druhá sada modelů.
- Endpoint bez výslovné výjimky vyžaduje přihlášení. Anonymní jsou přihlášení, obnova tokenu,
  odhlášení, health checks, `/version`, upload a download jednorázovým odkazem
  `/api/file-links` i `/api/file-links/text` (přihlášením je odkaz sám, SDD-023), 404 pod `/api`, v každém prostředí
  `/openapi/v1.json` a v Development `/scalar`.
- Přihlášení nese cookie, nebo API token v hlavičce `Authorization: Bearer` (SDD-006). OpenAPI
  dokument deklaruje schéma Bearer.
- Založení odpovídá 201 s hlavičkou `Location` na detail nového záznamu; u souboru a verze míří na
  stažení obsahu, detail souboru není, u verze textu na její čtení. Založení záznamu, který nemá detail, odpovídá 201 bez
  `Location`: API token a štítek. Upload, který nic neuloží, protože se obsah shoduje s aktuální
  verzí, odpovídá 200; stejně uložení textu. Komentář odpovídá 204 i na založení. Editace a smazání odpovídají 204.
- Hodnota enumerace jde v těle, v query stringu i v argumentu nástroje MCP jako název.
  Číslo v těle a v argumentu MCP ani neznámá hodnota se nepřijme (v API 400, v MCP chyba nástroje).
- Každý výpis bere stránku, směr řazení, svůj řadicí klíč a hledaný text; k tomu zúžení své
  agendy. Rozsah dat, kontakt a štítky berou výpisy spisů a úkonů; výpis kontaktů je nezná,
  protože kontakt nenese štítek, kontakt ani datum. Výpis nepřijímá parametr, který neuplatní.
- Stránka je povinná: `Skip` od nuly, `Take` od 1 do 100. Výpis bez `Take` je 400. Odpověď nese
  vedle položek celkový počet všeho, co filtr nechal, bez ohledu na stránku.
- Filtr štítků bere více štítků; položka musí nést všechny.
- Výjimka je hledání napříč entitami: skupina nese nejvýše 3 položky a celkový počet.

### Velikost těla požadavku

Tělo požadavku má nejvýše 64 kB (65 536 bajtů), větší je 413. Vyšší limit má jen upload souboru,
verze a textu, i jednorázovým odkazem (SDD-012), a `/mcp` 1 MB kvůli textu v argumentu (SDD-023).
Argumenty ostatních nástrojů MCP mají dál nejvýš 64 kB.

### Limity požadavků

Limitem prochází přihlášení, obnova tokenu a ostatní zápisy pod `/api/auth/**`, přihlášené
endpointy včetně; partition je adresa volajícího: přihlášení 5 za minutu, obnova tokenu 60,
ostatní zápisy 10. Čtení (GET a HEAD) pod `/api/auth/**` limit nemá.
Vše ostatní je bez limitu, health checks a požadavky s API tokenem včetně. Odmítnutí je 429
s `Retry-After`.

### Zdroje

| Zdroj | Routy |
| --- | --- |
| Spisy | `/api/cases`, `/api/cases/{id}`; počty podle stavu `/api/cases/counts`, strom souborů spisu `/api/cases/{id}/file-tree` |
| Úkony | výpis a založení `/api/acts` (spis v těle), detail `/api/acts/{actId}`, stav `/api/acts/{actId}/status` (PUT, prázdný stav ho zruší, Odesláno nastaví neodeslanému úkonu, který není příchozí, dnešní datum) |
| Kontakty | `/api/contacts`, `/api/contacts/{id}` |
| Soubory | výpis a upload `/api/acts/{actId}/files`, archiv souborů úkonu `/api/acts/{actId}/files/archive` a spisu s podřízenými spisy `/api/cases/{id}/files/archive`, oba s volitelným `?includeVersions=true`, přejmenování a smazání `/api/files/{id}`, download `/api/files/{id}/content`, podepsaná podoba PDF `/api/files/{id}/signed-revisions/{number}/content`, verze `/api/files/{id}/versions` (výpis, upload nové verze) a `/api/files/{id}/versions/{number}` (smazání), vrácení verze `/api/files/{id}/versions/{number}/restore`, hlavní soubor `/api/files/{id}/main` (PUT nastaví, DELETE zruší), ověření podpisu datové zprávy `/api/files/{id}/signature` a podepisující podepsaného souboru `/api/files/{id}/signers` a jejich ověření `/api/files/{id}/signers/verification`, uložený text `/api/files/{id}/text` (GET vrátí stránku textu, PUT uloží novou verzi textu, POST ho nechá vytvořit znovu, s volitelným `?model=` a `?page=`, a odpoví 202), výpis textů souboru a jeho částí `/api/files/{id}/text/parts`, verze textu `/api/files/{id}/text/versions` a jejich vrácení `/api/files/{id}/text/versions/{number}/restore`, zrušení značky Pokyny pro AI `/api/files/{id}/text/flag?textVersion=` (DELETE), výpis souborů bez přepisu `/api/files/missing-text`; upload souboru a verze bere `?withoutModel=true` (SDD-012); text a vrácení jeho verze, části, obsah, podepsaná podoba, podpis i podepisující a jejich ověření berou volitelné `?version=`, čtení textu i `?textVersion=` a `?page=`, všechny operace s jedním textem i obsah `?part=` s cestou části (SDD-012) |
| Komentáře | na vlastníku, `…/comments`, `…/comments/{id}` |
| Hledání | `/api/search?q=`, viz [SDD-021](sdd-021-vyhledavani.md) |
| Štítky | `/api/labels`, `/api/labels/{id}`; přidělení na vlastníku `…/labels` |
| API tokeny | `/api/api-tokens`, zrušení `/api/api-tokens/{id}`; jen přihlášení v prohlížeči (SDD-006) |
| AI asistent | nastavení `/api/ai/settings`, klíč `/api/ai/key` (PUT uloží, DELETE smaže), spotřeba `/api/ai/usage` (parametr `period` je okamžik uvnitř období, bez něj platí aktuální), zkouška spojení `/api/ai/test` (POST), viz [SDD-024](sdd-024-ai-asistent.md); jen přihlášení v prohlížeči (SDD-006) |
| Jednorázové odkazy | `/api/file-links?secret=`: GET stáhne obsah, PUT s `&fileName=` nahraje surové bajty, PUT `/api/file-links/text?secret=` uloží text; bez přihlášení (SDD-023) |
| MCP | `/mcp`, nástroje nad všemi zdroji výše kromě API tokenů, AI asistenta, archivu souborů a stromu souborů spisu; jen API token (SDD-023) |

- Id v routách je `Guid`.
- Tenanta i uživatele dodává kontext požadavku; endpoint ani dotaz nikdy neberou id tenanta
  parametrem (SDD-006).
- Upload a download jdou přes ručně psaný klient, ne přes generovaný: generátor neumí
  multipart formulář ani proud bajtů. Upload nové verze také. Výpis, přejmenování a smazání souboru,
  hlavní soubor a výpis, smazání a vrácení verzí jdou přes generovaný. Jednorázové odkazy generovaný klient
  nemá; vydávají je nástroje MCP.
- Upload jednorázovým odkazem drží pravidla uploadu (SDD-012) a odpovídá jako upload na vlastníku.
  Download jednorázovým odkazem odpovídá jako download obsahu a nese `Cache-Control: no-store`.
  Neznámý, použitý nebo prošlý odkaz je 404.

## Rozhodnutí

- Úkony v API: ploché `/api/acts` / vnořené pod spis. Platí ploché: úkon se pozná jen podle
  svého id, spis nese tělo založení a filtr výpisu.
- Stránkování: bez něj / `Skip` a `Take` na každém výpisu. Platí `Skip` a `Take`, povinná
  velikost stránky a celkový počet v odpovědi.
- Dashboard: vlastní endpoint / skládání z API entit. Platí skládání z API entit; počty spisů
  drží zdroj spisů, žádný dashboardový endpoint není.
- Komentáře a soubory: vlastní ploché zdroje / pod vlastníkem. Platí pod vlastníkem; komentář
  visí na spisu nebo úkonu, soubor jen na úkonu.

## Dopady

Chybové odpovědi drží SDD-004.
