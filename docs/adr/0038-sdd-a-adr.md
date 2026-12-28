# ADR-0038: SDD říká jak a ADR proč

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** odvozený

## Kontext

SDD závazně popisují návrh jednotlivých oblastí. Šablona SDD zapisuje u sporných bodů možnosti
a volbu a zdůvodňování z textu vylučuje; pravidla psaní žádají říkat, co platí, ne proč. Důvod
rozhodnutí tak zůstával v popisu pull requestu, nebo nikde. Co je ADR, říká
[SHR-0006](shared/SHR-0006-zaznamy-rozhodnuti.md).

## Rozhodnutí

- SDD závazně popisuje jednu oblast návrhu: co platí, v přítomném čase, bez historie.
- SDD říká produktové pravidlo nebo limit, ne implementaci.
- SDD a testovací data jsou česky.
- SDD nejmenují milníky.
- ADR na SDD a kód odkazuje, neopisuje je.
- SDD mění AI sama v commitu změny chování, kterou SDD popisuje. Kód, který SDD vyvrací nad rámec
  té změny, je otázka vlastníkovi.

Odvozeno: vrstvu ADR i pravidlo zadal vlastník a motiv zdroje neuvádějí. Vyplývá z toho, že šablona
SDD i pravidla psaní drží důvody mimo text, takže neměly v repozitáři místo.

## Zvažované alternativy

- **Důvody přímo v SDD.** Šablona SDD je vylučuje: žádná historie a žádné zdůvodňování mimo místa,
  kde by text bez důvodu mátl.
- **Důvody jen v popisech pull requestů.** Stav před ADR; u části rozhodnutí důvod chybí.
- **Vize jako zdroj pravdy o tom, co se staví.** Platila od PR #37; zanikla s produktovou smyčkou.
- **Návrhy obrazovek jako další druh dokumentu.** PR #880 složku `docs/design/` odstranil; vzhled
  řídí SDD-020 a tokeny. Zdroje důvod neuvádějí.
- **Zámek i na SDD.** Platil a byl uvolněn (PR #376, #807).

## Důsledky

- Změna rozhodnutí mění ADR a podle rozsahu i SDD.

## Zdroje

- PR #37, #270, #304, #376, #807, #880
- [SDD](../sdd/README.md) a jejich [šablona](../sdd/sdd-000-template.md)
- [CLAUDE.md](../../CLAUDE.md), [`instructions.md`](../../.claude/rules/instructions.md),
  [`writing.md`](../../.claude/rules/writing.md)
