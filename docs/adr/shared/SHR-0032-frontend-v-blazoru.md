# SHR-0032: Frontend v Blazoru je WebAssembly v prohlížeči a se serverem mluví jen přes API

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-08-01
- **Oblast:** Architektura
- **Důvod:** doložený
- **Platí pro:** `blazor`

## Kontext

Frontend v Blazoru může běžet na serveru, nebo jako WebAssembly v prohlížeči. Proč Blazor, a ne
jiný frontendový framework, zapsané není.

## Rozhodnutí

- Frontend je Blazor WebAssembly: běží v prohlížeči a se serverem mluví jen přes API.
- Blazor WebAssembly potřebuje v CSP `script-src 'wasm-unsafe-eval'`.
- Okno pro nečekané chyby je mimo Blazor, aby fungovalo i před jeho startem a po jeho pádu.

## Zvažované alternativy

- Blazor Server: zvolené je WebAssembly, server je bezstavové API.
- Okno jako komponenta v Blazoru a vedle ní náhradní bez Blazoru: dvě podoby téhož okna.

## Důsledky

- Server nedrží stav rozhraní.
- Okno chyb se píše a udržuje mimo komponenty Blazoru.
- Komponenty jsou [vlastní](SHR-0033-vlastni-komponenty.md) a knihovny JavaScriptu přicházejí
  [z npm](SHR-0035-knihovny-prohlizece-z-npm.md).

## Zdroje

- [ASP.NET Core Blazor hosting models](https://learn.microsoft.com/aspnet/core/blazor/hosting-models)
- [ASP.NET Core Blazor: Content Security Policy](https://learn.microsoft.com/aspnet/core/blazor/security/content-security-policy)
