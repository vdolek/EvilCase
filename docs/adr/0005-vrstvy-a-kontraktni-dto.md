# ADR-0005: Vrstvy drží projekty a test vrstvení; služby vracejí kontraktní DTO

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-04
- **Oblast:** Architektura
- **Důvod:** doložený

## Kontext

Business logika se usadila v projektu `EvilCase.Data` a ten získal referenci na kontrakt API, aby
entity promítal přímo do DTO (PR #127). Vrstvení bylo konvencí, kterou nic nehlídalo.

## Rozhodnutí

- Závislosti vedou `App → Api.Client → (HTTP) → Api → Business → Data`; `Api.Contract` a `Domain`
  leží pod nimi. Šipka je přímá reference projektu; všechny drží SDD-001.
- `LayerTests` má jeden případ na každé sestavení: jeho reference jsou podmnožinou šipek SDD-001.
- Business služba vrací kontraktní DTO. Druhá sada modelů ani mapovací vrstva není.
- Entity v `Data` jsou jen schéma. Pravidla žijí ve službách `Business`; čisté pravidlo je v
  `Domain`, který nemá závislosti, a testuje se bez databáze.
- Zápis, který může selhat, odpovídá enumerací výsledku, samotnou nebo jako případ sjednocení
  (`union`) s výsledkem.
- `EvilCase.Auth` a `EvilCase.Files` jsou uzavřené moduly mimo vrstvení.

Důvod uvádí PR #127: po rozdělení do projektů hlídá vrstvení kompilátor, ne konvence. Kontraktní DTO
ze služby drží projekci výpisu v jednom SQL dotazu a akci kontroleru na jednom řádku.

## Zvažované alternativy

- **Business modely s mapováním na DTO.** SDD-001 volí kontraktní DTO všude; důvod je výše.
- **Bohaté doménové entity.** SDD-001 volí služby nad schématem. Zdroje důvod neuvádějí.
- **Enumerace výsledku vedle nullable hodnoty.** Platila do PR #761. Zdroje důvod neuvádějí.
- **Test na jednotlivé šipky.** Do PR #821 hlídal jen některé; nová zakázaná reference prošla.

## Důsledky

- Změna tvaru na drátě zasahuje do `Business`.
- Nová reference mezi projekty mění SDD-001 i tabulku v `LayerTests`.
- Konstantu kompilátor vloží do volajícího a referenci po ní nenechá; tu test nevidí.

## Zdroje

- PR #127, #761, #821
- [SDD-001](../sdd/sdd-001-architektura.md), oddíly Vrstvy a Rozhodnutí
- [`.claude/rules/business.md`](../../.claude/rules/business.md),
  [`LayerTests.cs`](../../src/Tests/EvilCase.Tests/Architecture/LayerTests.cs)
