# ADR-0006: Typovaný API klient tvoří vlastní generátor ze zdrojů kontrolerů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-07-30
- **Oblast:** Architektura
- **Důvod:** doložený

## Kontext

Frontend volá API klientem generovaným při sestavení
([SHR-0034](shared/SHR-0034-generovany-klient-api.md)). První řešení drželo zdroj pravdy v
rozhraních Refit, která kontrolery implementovaly (PR #17).

## Rozhodnutí

- Generátor zdrojového kódu čte při sestavení zdroje kontrolerů a vytváří typované klienty
  v `EvilCase.Api.Client`; klient na projektu API nezávisí.
- DTO jsou v `EvilCase.Api.Contract`.
- Tvar kontrolerů hlídají analyzátory jako chyby sestavení. Diagnostika `EC0xxx` a `EC1xxx` je
  specifikací; neobchází se.
- Upload a download souborů jdou ručně psaným klientem: generátor neumí multipart formulář ani proud
  bajtů.
- Generátor a analyzátory jsou projekty tohoto řešení a testují se v něm.

## Zvažované alternativy

- **Rozhraní Refit jako zdroj pravdy.** PR #18 je den po zavedení nahradil generátorem. Zdroje důvod
  neuvádějí.

## Důsledky

- Nová akce kontroleru dostane klienta sestavením, bez ruční práce.
- Tvar kontroleru je pevný: routa nese prefix `api/` přímo v šabloně, protože ji generátor čte ze
  zdroje; kontroler nemá konstruktor a každý parametr akce nese výslovný atribut vazby.
- Generátor je vlastní kód, který se udržuje spolu s aplikací.

## Zdroje

- PR #17, #18, #26, #890
- [README.md](../../README.md), oddíl Komunikace frontendu s API
- [SDD-001](../sdd/sdd-001-architektura.md), [SDD-005](../sdd/sdd-005-api-konvence.md)
- [`.claude/rules/api.md`](../../.claude/rules/api.md)
