# EC-0032: Zámek přihlášení po dvojici e-mail a adresa a známá zařízení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Zámek na účtu dovoloval komukoli, kdo zná e-mail, držet uživatele zamčeného: pět chybných hesel
každých 15 minut z jednoho počítače stačí a limit požadavků na adresu tomu nebrání.

## Rozhodnutí

- Chybná hesla zamykají dvojici e-mail a adresa; u IPv6 je adresou síť /64.
- Strop na e-mail ze všech adres omezuje hádání z mnoha adres.
- Prohlížeč, ze kterého se uživatel přihlásil, je známé zařízení: strop na e-mail ho nezastaví.
  Zámek adresy platí i pro něj a navíc má vlastní zámek ze všech adres pro případ úniku cookie.
- Pokus se započítá v databázi před ověřením hesla. Neznámý e-mail se počítá stejně.
- E-mail se v počítadle neukládá v čitelné podobě, jen jako otisk; uhodnutelný e-mail lze
  k otisku přiřadit. Z tokenu zařízení se ukládá jen otisk.

Pravidla a čísla nese [SDD-006](../sdd/sdd-006-tenance-a-ucty.md).

## Zvažované alternativy

- **Zámek celého účtu.** Dřívější stav; cizí pokusy zamknou uživatele.
- **Žádný strop na e-mail.** Hádání z mnoha adres by nemělo horní mez.
- **Strop i pro známé zařízení.** Kdo zná e-mail, by uživatele stropem zamkl.
- **Jen limit požadavků na adresu.** Nebrání hádání z mnoha adres.

## Důsledky

- Z nového prohlížeče se uživatel nepřihlásí, dokud trvá strop, který vyčerpal někdo cizí.
- Odhlášení, ani odhlášení ze všech zařízení, známé zařízení nezapomene.
- Zámek je vlastní kód; jeho změna prochází security review.

## Zdroje

- [SDD-006](../sdd/sdd-006-tenance-a-ucty.md), [EC-0018](EC-0018-prihlaseni-cookie-a-rotujici-refresh-token.md)
- [LoginLockout.cs](../../src/Common/EvilCase.Auth/LoginLockout.cs),
  [AuthService.cs](../../src/Common/EvilCase.Auth/AuthService.cs)
