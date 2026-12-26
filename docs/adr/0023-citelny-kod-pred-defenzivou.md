# ADR-0023: Čitelný kód má přednost před vyčerpávající korektností a defenzivou

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-06
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód se plnil obranou, kterou žádné volání nedosáhne. PR #343 odstranil 51 kontrol
`ArgumentNullException.ThrowIfNull` na nenulovatelných parametrech ve 34 souborech.

## Rozhodnutí

- Čistý a čitelný kód má přednost před vyčerpávající korektností: žádná kontrola null u toho,
  co null být nemůže, žádný `try`/`catch`, který výjimku jen znovu vyhodí, žádná validace
  argumentů uvnitř interní metody.
- Žádný typ ani metoda pro jediné místo volání. Toto pravidlo nahradil
  [ADR-0043](0043-bezna-zavislost-a-pomocna-metoda.md).
- Žádná mašinerie dřív, než ji volající potřebuje; odložené značí jednořádkový komentář.
- Nález analyzátoru se opraví, nepotlačí.

Důvod potvrdil vlastník: malá a čitelná kódová báze má větší cenu než ošetření vzácných
okrajových případů. Opravy bezpečnosti a ztráty dat se dělají vždy. Jinde má přednost nejmenší
oprava, například odmítnutí akce se zprávou.

## Zvažované alternativy

- **Ošetřit každý okrajový případ.** Neplatí z důvodu, který potvrdil vlastník.
- Jinou alternativu zdroje neuvádějí.

## Důsledky

- Vzácný okrajový případ skončí odmítnutím místo zvláštní větve: druhé přetažení souborů během
  nahrávání aplikace odmítne a požádá o vyčkání (commit 580786d0).
- Část pravidla vynucuje sestavení: analyzátor `EB0005` hlásí kontrolu null u nenulovatelného
  parametru jako chybu (PR #343).
- Pravidla, která vlastník opakoval v review, jsou zapsaná v `code.md` a `csharp.md` (PR #350).

## Zdroje

- PR #229, #343, #350
- Commit 580786d0
- [`.claude/rules/code.md`](../../.claude/rules/code.md),
  [`.claude/rules/csharp.md`](../../.claude/rules/csharp.md)
- [`src/.editorconfig`](../../src/.editorconfig)
