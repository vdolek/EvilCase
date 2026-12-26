# ADR-0038: Vize říká co, SDD jak a ADR proč

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** odvozený

## Kontext

Vize popisuje, co se staví, a SDD závazně popisují návrh jednotlivých oblastí. Šablona SDD zapisuje
u sporných bodů možnosti a volbu a zdůvodňování z textu vylučuje; pravidla psaní žádají říkat, co
platí, ne proč. Důvod rozhodnutí tak zůstával v popisu pull requestu, nebo nikde.

## Rozhodnutí

- Vize je zdroj pravdy o tom, co se staví. Roadmapa žije v GitHub Issues.
- SDD závazně popisuje jednu oblast návrhu: co platí, v přítomném čase, bez historie. Každý milník
  vize jmenuje SDD, která ho řídí.
- ADR zaznamenává jedno významné rozhodnutí, jeho důvod a zvažované alternativy. Na vizi, SDD a kód
  odkazuje, neopisuje je.
- Nové nebo změněné významné rozhodnutí nese své ADR ve stejném pull requestu.
- Vizi mění jen vlastník; SDD se mění v commitu změny chování
  ([ADR-0031](0031-chranene-soubory-meni-jen-vlastnik.md)).

Odvozeno: vrstvu ADR i pravidlo zadal vlastník a motiv zdroje neuvádějí. Vyplývá z toho, že šablona
SDD i pravidla psaní drží důvody mimo text, takže neměly v repozitáři místo.

## Zvažované alternativy

- **Důvody přímo v SDD.** Šablona SDD je vylučuje: žádná historie a žádné zdůvodňování mimo místa,
  kde by text bez důvodu mátl.
- **Důvody jen v popisech pull requestů.** Stav před ADR; u části rozhodnutí důvod chybí.
- **Návrhy obrazovek jako další druh dokumentu.** PR #880 složku `docs/design/` odstranil; vzhled
  řídí SDD-020 a tokeny. Zdroje důvod neuvádějí.

## Důsledky

- Změna rozhodnutí mění ADR a podle rozsahu i SDD a vizi.
- Co je významné rozhodnutí, říká rejstřík ADR: určuje tvar aplikace nebo způsob práce a jeho
  změna by se dotkla víc než jednoho souboru.
- ADR, jehož rozhodnutí přestalo platit, se nepřepisuje: dostane stav Nahrazeno nebo Zrušeno.

## Zdroje

- PR #37, #270, #304, #880
- [Vize](../product/vision.md), [SDD](../sdd/README.md) a jejich
  [šablona](../sdd/sdd-000-template.md), [rejstřík ADR](README.md)
- [CLAUDE.md](../../CLAUDE.md), [`instructions.md`](../../.claude/rules/instructions.md),
  [`writing.md`](../../.claude/rules/writing.md)
