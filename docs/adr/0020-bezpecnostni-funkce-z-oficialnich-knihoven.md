# ADR-0020: Bezpečnostní funkce stojí na oficiálních knihovnách; vlastní kryptografie se nepíše

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace hashuje hesla, vydává a ověřuje tokeny, ověřuje elektronické podpisy a časová razítka
a staví řetězce certifikátů. Hesla do PR #891 hashovala vlastní třída.

## Rozhodnutí

- Bezpečnostní funkce staví na oficiálních a běžně používaných knihovnách. Vlastní kryptografie
  se nepíše.
- Hesla hashuje `PasswordHasher` z ASP.NET Core Identity. JWT ověřuje JwtBearer od Microsoftu.
- Podpisy a časová razítka čtou `SignedCms` a `Rfc3161TimestampToken`, cestu certifikátů staví
  BouncyCastle, podpisová pole PDF hledá PdfPig.
- MCP server běží na oficiálním SDK.
- Vlastní kód nad knihovnami jen rozhoduje o jejich výsledku: kdo smí pečetit, která autorita
  platí a jak se stav převede na verdikt.

Důvod potvrdil vlastník: vlastnoručně psaný bezpečnostní kód je riziko, prověřeným knihovnám se
dá věřit.

## Zvažované alternativy

- **Vlastní třída pro hash hesla.** Nahradil ji `PasswordHasher` z ASP.NET Core Identity. Uložené
  hashe přestaly platit a hesla se nastavují ručně (PR #891).
- **Stavba cesty přes `X509Chain`.** Popisuje [ADR-0021](0021-overovani-podpisu-na-serveru.md).

## Důsledky

- Pravidlo není zapsané v `.claude/rules/`. Platí tímto ADR a praxí citovaných pull requestů.
- Změnu závislosti i změnu autentizace rozhoduje vlastník předem.
- Zranitelnost v knihovně se řeší její aktualizací (PR #794).
- Co knihovna neumí, doplní malý vlastní kód; BouncyCastle nezpracuje rozšířené užití klíče, proto
  ho kontroluje `ExtendedKeyUsageChecker` (PR #652).

## Zdroje

- PR #643, #652, #686, #794, #891
- [`.claude/rules/code.md`](../../.claude/rules/code.md)
- [`src/Directory.Packages.props`](../../src/Directory.Packages.props)
