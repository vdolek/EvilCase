# EC-0007: Izolaci tenantů vynucuje filtr na čtení a kontrola na zápisu; účty vznikají jen seedem

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-21
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Dnes aplikaci používá jeden tenant s jedním uživatelem; tenance je přesto vynucený model, ne
rezervovaný sloupec. Únik dat mezi tenanty bere SDD-006 jako kritickou chybu.

## Rozhodnutí

- Account zastřešuje tenanty. `TenantId` nese každá entita kromě těch, které SDD-006 jmenuje.
- Každá tenantová entita má filtr dotazů na `TenantId`. Tenanta i uživatele dodává jen kontext
  požadavku; dotaz nebere `tenantId` jako parametr.
- Zápis doplní `TenantId` a `UserId` nové řádky z kontextu a odmítne řádek cizího tenanta nebo
  cizího uživatele.
- Unikátní indexy tenantových entit začínají `TenantId`. Id z cizího tenantu odpoví 404.
- Account, Tenant a první administrátor vznikají jen seedem při startu, do prázdné tabulky
  uživatelů. Registrace ani správa účtů v UI není.

## Zvažované alternativy

- **Jen ruční omezení v každém dotazu.** SDD-006 volí filtr a kontrolu. U volby důvod neuvádí;
  o izolaci říká, že únik je kritická chyba.
- **403 na cizí tenant.** Existence cizích dat nesmí uniknout (SDD-004).
- **Registrace v UI.** Registrace, pozvánky a více uživatelů v tenantu vede
  [EC-0001](EC-0001-prvni-pouzitelny-zaklad.md) jako non-goal.

## Důsledky

- Konvenční test nepustí tenantovou entitu bez filtru ani novou entitu mimo tenant.
- Hledání uživatele dřív, než je tenant známý, filtr obchází: přihlášení, obnova tokenu, ověření
  API tokenu, jednorázový odkaz a seedy.
- Hromadný zápis jde mimo kontrolu zápisu a omezení jmenuje sám (SDD-018).
- Aplikace nemá cestu, jak založit další účet, tenant nebo uživatele.

## Zdroje

- PR #270, #330
- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md), oddíly Model, Izolace a Rozhodnutí
- [SDD-003](../sdd/sdd-003-testovani.md), [SDD-004](../sdd/sdd-004-validace-a-chyby.md),
  [SDD-018](../sdd/sdd-018-prace-s-databazi.md); [EC-0001](EC-0001-prvni-pouzitelny-zaklad.md)
- [`.claude/rules/business.md`](../../.claude/rules/business.md), oddíl Tenancy
