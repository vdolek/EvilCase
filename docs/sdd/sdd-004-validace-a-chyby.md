# SDD-004 — Validace a chyby

- **Stav:** platí
- **Související SDD:** [005](sdd-005-api-konvence.md), [006](sdd-006-tenance-a-ucty.md)

## Rozsah

Kde se co validuje, tvar chyb API a chování formulářů a potvrzení.

## Popis

### Vrstvy validace

- Kontrakt API nese povinnost, délky a formát každého pole.
- Business vrstva: pravidla nad daty — cyklus v hierarchii, formát a unikátnost čísla, jen
  autor komentáře, odkazovaný kontakt.
- Databáze je poslední pojistka: unikátnost, XOR vlastníka, cizí klíče.

Text se ukládá oříznutý a nepovinné pole, které přijde prázdné, se ukládá jako prázdná hodnota.

### Chyby API

Každá chybová odpověď je Problem Details (RFC 9457).

| Stav | Kdy |
| --- | --- |
| 400 | validace vstupu; chyby po polích v `errors` |
| 401 | bez přihlášení |
| 403 | úprava nebo smazání komentáře, který napsal jiný uživatel; změna nastavení AI bez role Admin |
| 404 | neexistující id v routě — i id z cizího tenantu |
| 409 | konflikt stavu: obsazené číslo nebo jméno, odkazovaný kontakt, cyklus v hierarchii, jediná verze souboru, zapnutí AI bez klíče, zkouška spojení bez klíče; neexistující id v těle požadavku; obnova přihlášení, kterou právě provedla jiná záložka |
| 413 | tělo požadavku nebo upload nad limit velikosti (SDD-005) |
| 422 | API klíč, který poskytovatel AI odmítl |
| 423 | zamčené přihlášení |
| 429 | překročený limit požadavků |
| 500 | bez detailů |
| 502 | poskytovatel AI neodpovídá |

Cizí tenant nikdy nevrací 403 — existence cizích dat nesmí uniknout. Uvnitř tenantu smí záznam změnit
a smazat kdokoli (SDD-006); 403 nese jen komentář, který smí upravit a smazat jen jeho autor
(SDD-013), a nastavení AI, které mění jen správce (SDD-024).

Id, které požadavek jmenuje a které neexistuje: v routě 404, v těle 409. Platí pro odkazovaný
kontakt v těle úkonu stejně jako pro chybějící spis nebo úkon v routě.

Obsazené číslo je 409 jen při editaci; založení si číslo přiděluje samo (SDD-008). Ručně
zapsané číslo mimo formát je 400 s chybou u pole.

### Frontend

- Formulář ukazuje chyby polí u polí, chybu požadavku nad formulářem.
- Mimo formulář: 401 po neúspěšném tichém refreshi přesměruje na `/login`, 404 vykreslí
  stav nenalezeno, selhání sítě vykreslí inline — chybu na formuláři, nebo prázdný stav
  na seznamu.
- Destruktivní operace se potvrzuje dialogem; kaskádové smazání jmenuje, co bere s sebou.

## Rozhodnutí

- Cizí tenant: 403 / 404. Platí 404.
- Konflikt čísla: tiché přegenerování / 409. Platí 409 — uživatel řeší kolizi sám.

## Dopady

Platí pro každý endpoint z SDD-005 a každý formulář agend SDD-009 až 013.
