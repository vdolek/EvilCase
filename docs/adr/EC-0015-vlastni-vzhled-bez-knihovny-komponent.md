# EC-0015: Vzhled: tokeny `ec-tokens.css` a primitiva `Ec`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-09-17
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Frontend začal na knihovně TabBlazor nad stylopisem Tabler (PR #19). Redesign v PR #501 nad něj
přidal vrstvu vlastních tokenů. Žádný dokument neříkal, z čeho se obrazovka skládá (PR #507).
Vlastní komponenty bez cizího vzhledu určuje [SHR-0033](shared/SHR-0033-vlastni-komponenty.md).

## Rozhodnutí

- Jediný zdroj barev, písem a rozměrů je `ec-tokens.css`.
- Obrazovka se skládá z vlastních komponent `Ec`.
- Ikony drží `AppIcons`.
- Cizí kód smí rozkládat a umísťovat prvky nebo řešit jednu věc, například editor nebo náhled
  souboru. Je schovaný za vlastní komponentou.
- Vzhled řídí SDD-020 a tokeny; statické návrhy obrazovek repozitář nedrží.
- Tmavá varianta není.

PR #19 píše, že TabBlazor měl jen beta sestavení, a PR #552 po jeho odchodu zpřísnil CSP.

## Zvažované alternativy

- **Přebarvit Tabler.** SDD-020 volí vlastní tokeny a primitiva. Zdroje důvod neuvádějí.
- **Nahradit TabBlazor jinou knihovnou komponent.** SDD-020 volí vlastní primitiva. Zdroje důvod
  neuvádějí.
- **Přepsat aplikaci najednou.** Migrovalo se po obrazovkách; TabBlazor a Tabler odešly, až byly
  všechny obrazovky na primitivech (PR #552).
- **Nativní `input type="date"`.** Nahradilo [EC-0046](EC-0046-vlastni-vyber-data-a-casu.md).
- **Nativní `select`.** Nahradilo [EC-0047](EC-0047-vlastni-rozbalovaci-seznam.md).
- **Závazné statické návrhy obrazovek.** Odstraněny v PR #880; vzhled řídí tokeny a SDD-020.

## Důsledky

- CSP nenese hash skriptu a `img-src` nepovoluje `data:` (PR #552).
- Tmavý režim není: paleta tokenů nemá tmavou variantu (PR #552).

## Zdroje

- PR #19, #501, #507, #552, #712, #880
- [SDD-020](../sdd/sdd-020-vzhled.md), oddíly Tokeny, Primitiva, Bez cizí knihovny a Rozhodnutí
- [`.claude/rules/app.md`](../../.claude/rules/app.md)
- [`ec-tokens.css`](../../src/App/EvilCase.App/wwwroot/css/ec-tokens.css)
