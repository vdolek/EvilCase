# ADR-0050: Klíče a tokeny se mění jen při podezření na únik nebo při vypršení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Nasazení potřebuje klíč k podpisu JWT, heslo databáze, token pro spuštění nasazení a případně klíč
k příjemci telemetrie. Uživatelé si vydávají API tokeny s pevnou platností
([ADR-0015](0015-api-tokeny-a-mcp-server.md)).

## Rozhodnutí

- Klíč nebo token se mění, když je podezření, že unikl, nebo když vyprší. Pravidelný termín výměny
  není.
- Postup výměny každého klíče a tokenu a to, co výměna rozbije, popisuje
  [deploy/README.md](../../deploy/README.md#výměna-klíčů-a-tokenů).

Rozhodl vlastník, důvod zapsaný není. ADR ho odvozuje z toho, že výměna bez podnětu stojí práci
a u klíče JWT přeruší rozpracované požadavky.

## Zvažované alternativy

- **Výměna v pevném intervalu.** Zdroje neuvádějí, proč neplatí.

## Důsledky

- Klíč, který unikne nepozorovaně, platí, dokud nevyprší; klíč JWT a heslo databáze nevyprší nikdy.
- Postup výměny se nepoužívá pravidelně; při změně klíče v kódu se proto upravuje i popis v
  `deploy/README.md`.

## Zdroje

- [`deploy/.env.example`](../../deploy/.env.example),
  [`AuthTokenService.cs`](../../src/Common/EvilCase.Auth/AuthTokenService.cs)
