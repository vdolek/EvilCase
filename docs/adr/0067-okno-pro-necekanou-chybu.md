# ADR-0067: Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Při nečekané chybě uživatel nedostal žádné hlášení.

## Rozhodnutí

- Okno otevře výjimka, kterou v prohlížeči nikdo nezachytil, odmítnutý příslib bez obsluhy a odpověď
  API 5xx.
- Výpadek připojení a odmítnutý vstup okno neotevřou. Zůstávají hláškou na stránce.
- Okno má nadpis „Něco se pokazilo“, popis, rozbalovací „Podrobnosti“, „Kopírovat“, „Zavřít“
  a „Načíst stránku znovu“.
- Podrobnosti nesou chybu, ID trasy, metodu a cestu požadavku, stránku, čas, verzi a prohlížeč,
  u chyby v prohlížeči i výpis volání. Nenesou parametry adresy, ani z adres ve výpisu, ani obsah požadavku a odpovědi.
- ID trasy je z `traceId` v Problem Details. Podle něj se požadavek najde v Seq.
- Dokud je okno otevřené, další chyba ho nezmění.
- Chyby z prohlížeče se na server neposílají.
- Okno staví jeden skript z DOM a tříd aplikace, takže funguje i před startem Blazoru a po pádu
  runtime. Skript vidí každý `fetch`; výjimky komponent mu předá poskytovatel logování.

## Zvažované alternativy

- Vlastní stránka chyby: zahodí, co uživatel na stránce rozepsal.
- Otevírat okno i při výpadku připojení: na mobilu je běžný a stránky pro něj hlášku mají.
- Posílat chyby z prohlížeče do logu: vlastník to zatím nechce. Chyba je jen v okně, odkud jde
  zkopírovat.
- Komponenta v Blazoru a vedle ní náhradní okno bez Blazoru: dvě podoby téhož okna.

## Důsledky

- Stránka při 5xx dál ukáže vlastní hlášku; okno k ní přidá podrobnosti.
- Odpověď 5xx z proxy ID trasy nemá, řádek pak chybí.
- Text výjimky v prohlížeči může obsahovat hodnotu, se kterou kód pracoval; uživatel ho před odesláním
  vidí.

## Zdroje

- [`error-dialog.ts`](../../src/App/EvilCase.App/ts/js/error-dialog.ts),
  [`error-report.ts`](../../src/App/EvilCase.App/ts/js/error-report.ts)
- [`.claude/rules/frontend.md`](../../.claude/rules/frontend.md)
- Schválený návrh vzhledu a rozhodnutí vlastníka z 2026-12-27, mimo repozitář
