# ADR-0061: Uživatel si mění heslo v aplikaci a v nastavení se odhlásí ze všech zařízení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Heslo šlo dřív nastavit jen seedem a odhlášení ze všech zařízení nemělo místo v nastavení.

## Rozhodnutí

- Uživatel si heslo mění v nastavení účtu; zadá současné a nové.
- Změna hesla ukončí ostatní přihlášení uživatele, přihlášení, ze kterého ji provedl, zůstane.
- V nastavení účtu se po potvrzení odhlásí ze všech zařízení, i z toho vlastního.
- Chování popisuje [SDD-006](../sdd/sdd-006-tenance-a-ucty.md).

## Zvažované alternativy

Neznámé.

## Důsledky

- Přístupový token odhlášeného zařízení doběhne nejvýš za 15 minut.
- API tokeny platí dál.

## Zdroje

- PR #922
- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md)
