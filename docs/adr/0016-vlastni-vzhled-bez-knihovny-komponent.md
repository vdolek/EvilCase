# ADR-0016: Vzhled stojí na vlastních tokenech a primitivech Ec, bez knihovny komponent

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-09-17
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Frontend začal na knihovně TabBlazor nad stylopisem Tabler (PR #19). Redesign v PR #501 nad něj
přidal vrstvu vlastních tokenů. Žádný dokument neříkal, z čeho se obrazovka skládá (PR #507).

## Rozhodnutí

- Jediný zdroj barev, písem a rozměrů je `ec-tokens.css`; komponenta nepíše hodnotu přímo.
- Obrazovka skládá jen vlastní komponenty `Ec` a nepoužije třídu cizí knihovny ani inline styl.
- Modál a datum jsou nativní prvky prohlížeče: `dialog` a `input type="date"`.
- Ikony mají jediný zdroj `AppIcons`, který drží jen ikony, které aplikace používá.
- Cizí kód smí jen pozicovat plovoucí prvky a je schovaný za vlastní komponentou.
- Vzhled řídí SDD-020 a tokeny; statické návrhy obrazovek repozitář nedrží.

Důvod potvrdil vlastník: aplikace nemá záviset na cizí knihovně komponent a cizím stylopisu.
PR #19 píše, že TabBlazor měl jen beta sestavení, a PR #552 po jeho odchodu zpřísnil CSP.

## Zvažované alternativy

- **Přebarvit Tabler.** SDD-020 volí vlastní tokeny a primitiva. Zdroje důvod neuvádějí.
- **Nahradit TabBlazor jinou knihovnou komponent.** SDD-020 volí vlastní primitiva. Zdroje důvod
  neuvádějí.
- **Přepsat aplikaci najednou.** Migrovalo se po obrazovkách; TabBlazor a Tabler odešly, až byly
  všechny obrazovky na primitivech (PR #552).
- **Závazné statické návrhy obrazovek.** Odstraněny v PR #880; vzhled řídí tokeny a SDD-020.

## Důsledky

- Každý nový prvek rozhraní, jeho stavy a ovládání klávesnicí píše aplikace sama.
- CSP nenese hash skriptu a `img-src` nepovoluje `data:` (PR #552).
- Tmavý režim není: paleta tokenů nemá tmavou variantu (PR #552).

## Zdroje

- PR #19, #501, #507, #552, #712, #880
- [SDD-020](../sdd/sdd-020-vzhled.md), oddíly Tokeny, Primitiva, Bez cizí knihovny a Rozhodnutí
- [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`ec-tokens.css`](../../src/App/EvilCase.App/wwwroot/css/ec-tokens.css)
