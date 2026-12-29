# EC-0019: Použité bezpečnostní knihovny

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace hashuje hesla, vydává a ověřuje tokeny, ověřuje elektronické podpisy a časová razítka
a staví řetězce certifikátů. Hesla do PR #891 hashovala vlastní třída. Že bezpečnostní funkce stojí
na oficiálních knihovnách, říká [SHR-0011](shared/SHR-0011-kod-a-testy.md).

## Rozhodnutí

- Hesla hashuje `PasswordHasher` z ASP.NET Core Identity. JWT ověřuje JwtBearer od Microsoftu.
- Podpisy a časová razítka čtou `SignedCms` a `Rfc3161TimestampToken`, cestu certifikátů staví
  BouncyCastle, podpisová pole PDF hledá PdfPig.
- Tajemství v databázi šifruje `AesGcm` z knihovny .NET
  ([EC-0044](EC-0044-api-klic-ai-zasifrovany-v-databazi.md)).
- MCP server běží na oficiálním SDK.
- Vlastní kód nad knihovnami jen rozhoduje o jejich výsledku: kdo smí pečetit, která autorita
  platí a jak se stav převede na verdikt.

## Zvažované alternativy

- **Vlastní třída pro hash hesla.** Nahradil ji `PasswordHasher` z ASP.NET Core Identity. Uložené
  hashe přestaly platit a hesla se nastavují ručně (PR #891).
- **Stavba cesty přes `X509Chain`.** Popisuje [EC-0020](EC-0020-overovani-podpisu-na-serveru.md).

## Důsledky

- Co knihovna neumí, doplní malý vlastní kód; BouncyCastle nezpracuje rozšířené užití klíče, proto
  ho kontroluje `ExtendedKeyUsageChecker` (PR #652).

## Zdroje

- PR #643, #652, #686, #794, #891
- [`.claude/rules/code.md`](../../.claude/rules/code.md)
- [`src/Directory.Packages.props`](../../src/Directory.Packages.props)
