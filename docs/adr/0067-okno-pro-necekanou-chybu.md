# ADR-0067: Okno chyb staví jeden skript mimo Blazor

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Okno pro nečekané chyby určuje [SHR-0026](shared/SHR-0026-okno-pro-necekane-chyby.md), jeho umístění
mimo Blazor [SHR-0032](shared/SHR-0032-frontend-v-blazoru.md).

## Rozhodnutí

- Okno staví jeden skript z DOM a tříd aplikace, takže funguje i před startem Blazoru a po pádu
  runtime.
- Skript vidí každý `fetch`; výjimky komponent mu předá poskytovatel logování.

## Zvažované alternativy

- **Komponenta v Blazoru a vedle ní náhradní okno bez Blazoru.** Dvě podoby téhož okna.

## Důsledky

- Okno se udržuje mimo komponenty Blazoru.

## Zdroje

- [`error-dialog.ts`](../../src/App/EvilCase.App/ts/js/error-dialog.ts),
  [`error-report.ts`](../../src/App/EvilCase.App/ts/js/error-report.ts)
- [`.claude/rules/frontend.md`](../../.claude/rules/frontend.md)
