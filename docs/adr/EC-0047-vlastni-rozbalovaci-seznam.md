# EC-0047: Hodnota se ze seznamu vybírá vlastním `EcSelect`; každý spodní panel na mobilu zavře stažení dolů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Rozbalený nativní `select` kreslí prohlížeč nebo telefon: nemá vzhled aplikace a neukáže ikonu.
Vlastník chce seznamy ve stylu aplikace, na mobilu jako spodní panel. Spodní panely se zavíraly
tlačítkem nebo klepnutím mimo; tažením dolů jen okno o aplikaci.

## Rozhodnutí

- Každý výběr jedné hodnoty ze seznamu jde přes `EcSelect`. Formulář ho používá jako `EcInputSelect`.
- Každá položka nese ikonu nebo barevnou tečku stavu, v seznamu i ve vybraném poli.
- Od `lg` se seznam otevře pod polem, pod `lg` jako spodní panel. Panel sdílí s `EcPicker` komponenta
  `EcDropdown`; umístění počítá Floating UI.
- Výběr platí hned klepnutím; panel nemá tlačítko na potvrzení.
- Každý spodní panel nese úchyt `EcSheetGrip` a zavře ho stažení dolů. Tah řídí jeden skript společný
  pro všechny panely.
- Test hlídá, že žádná obrazovka nepoužívá nativní `select`.

## Zvažované alternativy

- **Nativní `select`.** Platil do tohoto ADR; rozbalený seznam nejde nastylovat ve všech
  podporovaných prohlížečích.
- **Nativní `select` na mobilu a vlastní seznam jen na desktopu.** Na mobilu by zůstal vzhled telefonu
  a položky bez ikon.

## Důsledky

- Nový výběr ze seznamu používá `EcSelect` nebo `EcInputSelect` a dodá ikonu ke každé položce.
- Řaditelný sloupec seznamu nese ikonu pro výběr Řazení.
- Nový spodní panel začíná prvkem `EcSheetGrip`.

## Zdroje

- [SDD-020](../sdd/sdd-020-vzhled.md), oddíly Primitiva, Mobil a Rozhodnutí
- [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`src/App/EvilCase.App/Components/Ec/EcSelect.razor`](../../src/App/EvilCase.App/Components/Ec/EcSelect.razor)
- [`src/App/EvilCase.App/ts/js/ec-sheet.ts`](../../src/App/EvilCase.App/ts/js/ec-sheet.ts)
