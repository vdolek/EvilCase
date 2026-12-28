# EC-0018: Prohlížeč se přihlašuje HttpOnly cookie s JWT a rotujícím refresh tokenem

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-20
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

První přihlášení drželo access token v JavaScriptu stránky a posílalo ho v hlavičce
`Authorization` (PR #35). Prostý odkaz na obsah souboru hlavičku nenese (PR #604).

## Rozhodnutí

- Access token (JWT, 15 minut) i rotující refresh token jsou v HttpOnly cookie s prefixem
  `__Host-` a `SameSite=Strict`. JavaScript token nevidí.
- Obnova refresh token utratí jedním podmíněným zápisem a vydá nový; uložený je jen jeho hash.
- Přihlášení vydrží 30 dní od posledního použití, nejdéle 90 dní od přihlášení.
- CSRF obranu drží `SameSite=Strict`, same-origin a kontrola původu zápisů do `/api`.
- Každý endpoint bez atributu vyžaduje přihlášení. Registrace je zavřená; prvního administrátora
  zakládá seed.
- Zámek po chybných heslech popisuje
  [EC-0032](EC-0032-zamek-prihlaseni-po-dvojici-e-mail-a-adresa.md). Limit požadavků kryje jen
  `/api/auth/**`.

## Zvažované alternativy

- **Access token v JavaScriptu stránky.** Dřívější stav. Prostý odkaz na soubor nebyl přihlášený;
  s cookie se soubor otevře i odkazem (PR #604, SDD-006).
- **Antiforgery token.** Frontend běží v témže procesu a same-origin drží obranu bez něj (SDD-001).
- **Pomalý hash refresh tokenu.** Token má 256 náhodných bitů; pomalý hash nic nepřidá (PR #35).
- **Registrace v UI.** SDD-006 volí jen seed. Zdroje důvod neuvádějí.

## Důsledky

- Nový anonymní endpoint i změnu autentizace a bezpečnostních hlaviček rozhoduje vlastník.
- Záložky obnovují přihlášení po jedné pod zámkem prohlížeče; bez něj zbývá jedno opakování po
  odpovědi 409 (PR #631).
- Aplikace nemá CORS a frontend nejde hostovat na jiném originu.
- Výměna klíče JWT přeruší rozpracované požadavky.

## Zdroje

- PR #35, #604, #605, #631
- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md), oddíly Autentizace a Rozhodnutí;
  [SDD-001](../sdd/sdd-001-architektura.md), [SDD-004](../sdd/sdd-004-validace-a-chyby.md)
- [`auth.md`](../../.claude/rules/auth.md), [`api.md`](../../.claude/rules/api.md),
  [`code.md`](../../.claude/rules/code.md) v `.claude/rules/`
