# EC-0013: REST API odpovídá Problem Details, cizí tenant je 404 a každý výpis stránkuje

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-10
- **Oblast:** API a integrace
- **Důvod:** doložený

## Kontext

API volá frontend, integrace i nástroje MCP. Všichni potřebují stejný tvar chyby, výpisu
a odpovědi na zápis. Odpověď nesmí prozradit, že záznam cizího tenantu existuje.

## Rozhodnutí

- Každá chybová odpověď je Problem Details (RFC 9457); stavy drží SDD-004. Výsledek business
  zápisu se na problém mapuje na jednom místě, ze kterého odpovídá REST i MCP.
- Id v routě, které neexistuje nebo patří cizímu tenantu, je 404. Neexistující id v těle je 409.
- Každý výpis bere povinnou stránku `Skip` a `Take` (1 až 100) a vrací celkový počet.
- Zdroj se pozná podle svého id; úkony jsou ploché `/api/acts`, komentář visí pod vlastníkem.
  Soubor se vypisuje a nahrává pod úkonem, operace nad existujícím souborem jde přes
  `/api/files/{id}` ([EC-0011](EC-0011-soubory-jen-na-ukonech.md)).
- Založení odpovídá 201 s hlavičkou `Location`, editace a smazání 204.
- Hodnota enumerace jde v těle jako název.

## Zvažované alternativy

- **403 na cizí tenant.** Existence cizích dat nesmí uniknout (SDD-004).
- **Výpis bez stránkování.** SDD-005 volí povinnou stránku. Proč je povinná, zdroje neuvádějí.
- **Úkony vnořené pod spis.** Platí ploché: úkon se pozná jen podle svého id (SDD-005).
- **Tiché přegenerování obsazeného čísla.** Platí 409: kolizi řeší uživatel sám (SDD-004).
- **Chyba sestavená zvlášť pro REST a pro MCP.** Platí jedno mapování, aby se nerozešly (PR #820).
- **Jiný tvar chyby než Problem Details.** Zdroje žádnou alternativu ani důvod volby neuvádějí.

## Důsledky

- Výpis bez `Take` je 400; klient, který chce všechno, stránkuje.
- 404 neřekne, zda záznam neexistuje, nebo patří jinému tenantu.
- Nový výsledek business zápisu dostane svůj problém v jednom mapování a platí pro REST i MCP.
- Neznámá cesta pod `/api` odpoví 404 jako Problem Details, nikdy stránkou frontendu.

## Zdroje

- PR #270, #428, #820
- [SDD-004](../sdd/sdd-004-validace-a-chyby.md), oddíly Chyby API a Rozhodnutí
- [SDD-005](../sdd/sdd-005-api-konvence.md), oddíly Tvar API a Rozhodnutí
- [`src/Api/EvilCase.Api/Problems/`](../../src/Api/EvilCase.Api/Problems/)
