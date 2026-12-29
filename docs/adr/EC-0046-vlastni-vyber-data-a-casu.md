# EC-0046: Datum a čas se píšou a vybírají vlastním polem `EcPicker`, vždy v českém tvaru

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Nativní `input type="date"` a `type="time"` ukazují datum a čas ve tvaru podle jazyka prohlížeče.
V prohlížeči v angličtině tak aplikace psala datum anglicky. Vlastník chce vlastní výběr data, který
má vždy český tvar. Rozsah dat zatím není potřeba; filtry seznamů mají Od a Do jako dvě data.

## Rozhodnutí

- Každé datum a čas jde přes `EcPicker`. Formulář ho používá jako `EcInputDate` a `EcInputTime`.
- Datum je vždy `9. 12. 2026`, čas `9:05` na 24 hodin. Pole přijme i jiný zápis (tečky, mezery,
  lomítka, pomlčky, dvoumístný rok; `930`, `9.30`) a po opuštění ho přepíše do tohoto tvaru.
- Kalendář je napsaný v Blazoru bez knihovny a bez JavaScriptu: měsíc od pondělí, šipky po měsíci
  a roce, Dnes a u nepovinného pole Vymazat. Čas nabízí seznam po 15 minutách.
- Od lg otevře kalendář klik do pole i na ikonu a psát jde dál. Pod lg otevře klepnutí na pole list
  zespodu bez klávesnice; v listu je pole na psaní.
- Test hlídá, že žádná obrazovka nepoužívá nativní pole data ani času.

## Zvažované alternativy

- **Nativní `input type="date"`.** Platilo do tohoto ADR; tvar data určuje jazyk prohlížeče.
- **Knihovna kalendáře jako webová komponenta.** Blazor by s ní mluvil přes JavaScript, což by přineslo
  víc kódu než vlastní mřížka dní.
- **Na mobilu pole s klávesnicí a list jen z ikony.** Klávesnice a list by se překrývaly; na telefonu
  se datum spíš vybírá.

## Důsledky

- Nové pole s datem nebo časem používá `EcInputDate`, `EcInputTime` nebo `EcPicker`.
- Výběr rozsahu dat zatím není.
- Klávesnicí se v kalendáři pohybuje jen tabulátorem; přístupnost aplikace nevyžaduje víc.

## Zdroje

- [SDD-020](../sdd/sdd-020-vzhled.md), oddíly Primitiva a Rozhodnutí
- [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`src/App/EvilCase.App/Components/Ec/EcPicker.razor`](../../src/App/EvilCase.App/Components/Ec/EcPicker.razor)
