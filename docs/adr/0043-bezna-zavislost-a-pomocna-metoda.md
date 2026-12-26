# ADR-0043: Udržovanou a široce používanou závislost smí agent přidat sám; pomocná metoda smí mít jedno místo volání

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

O každé změně závislosti mimo Dependabot rozhodoval předem vlastník
([ADR-0026](0026-aktualizace-zavislosti.md)). Typ ani metoda pro jediné místo volání vznikat nesměly
([ADR-0023](0023-citelny-kod-pred-defenzivou.md)).

## Rozhodnutí

- Závislost, která je udržovaná a široce používaná, smí agent přidat bez ptaní. O jiné rozhoduje
  předem vlastník.
- Funkce nebo typ smí mít jedno místo volání, když pojmenuje krok nebo výsledek. Obal, který jen
  předává volání dál, nevzniká.
- Celkový limit délky instrukcí je 428 řádků. Zvedl se o řádky pravidel, která vlastník schválil
  ([ADR-0030](0030-instrukce-pro-ai.md)).

Pravidla nese [`code.md`](../../.claude/rules/code.md).

## Zvažované alternativy

- **O každé závislosti rozhoduje předem vlastník.** Platilo do tohoto rozhodnutí.
- **Žádný typ ani metoda pro jediné místo volání.** Platilo do tohoto rozhodnutí.

## Důsledky

- Kdy je závislost široce používaná a kdy funkce pojmenovává krok, je na úsudku agenta. Vlastník
  to vidí v pull requestu.

## Zdroje

- [`.claude/rules/code.md`](../../.claude/rules/code.md),
  [`.claude/instruction-limits.json`](../../.claude/instruction-limits.json)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
