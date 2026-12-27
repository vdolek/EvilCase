# ADR-0049: Zranitelnosti a tajemství hlídají služby GitHubu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Repozitář je veřejný ([ADR-0002](0002-verejny-repozitar-bez-licence-a-realnych-dat.md)) a závislosti
aktualizuje Dependabot ([ADR-0026](0026-aktualizace-zavislosti.md)). Repozitář nemá vlastní
nástroj na hledání zranitelností v kódu, závislostech ani uniklých tajemství.

## Rozhodnutí

V nastavení repozitáře na GitHubu jsou zapnuté:

- Dependabot alerts na zranitelné a škodlivé balíčky a bezpečnostní aktualizace Dependabotu,
- secret scanning s push protection,
- code scanning CodeQL ve výchozím nastavení pro všechny jazyky repozitáře,
- soukromé hlášení zranitelností.

Nic z toho nemá soubor v repozitáři; stav drží nastavení na GitHubu.

CodeQL uvádí podporu C# do verze 14 a .NET do verze 10. Aplikace stojí na .NET 11, takže CodeQL
může chybu v kódu, který používá novější jazyk nebo knihovny, přehlédnout.

Rozhodl vlastník, důvod zapsaný není. ADR ho odvozuje z toho, že služby jsou pro veřejný repozitář
k dispozici bez vlastní údržby.

## Zvažované alternativy

Zdroje žádné neuvádějí.

## Důsledky

- Nález se ukáže v záložce Security na GitHubu; push s rozpoznaným tajemstvím GitHub odmítne.
- Bezpečnostní aktualizace Dependabotu přicházejí jako pull requesty mimo týdenní plán.
- Mezeru CodeQL u .NET 11 nic jiného nekryje.

## Zdroje

- [CodeQL: Supported languages and frameworks](https://codeql.github.com/docs/codeql-overview/supported-languages-and-frameworks/)
- [`.github/dependabot.yml`](../../.github/dependabot.yml)
