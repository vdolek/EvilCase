# EC-0038: Výjimky CSP a jeden origin

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Jeden proces obsluhuje API, MCP server i frontend ([EC-0003](EC-0003-jeden-proces-a-blazor-webassembly.md)).
Prohlížeč se přihlašuje cookie ([EC-0018](EC-0018-prihlaseni-cookie-a-rotujici-refresh-token.md)),
takže o tom, co smí stránka načíst a kdo smí na API zapisovat, rozhoduje server. Sadu hlaviček
určuje [SHR-0018](shared/SHR-0018-bezpecnostni-hlavicky.md).

## Rozhodnutí

Nad sadu hlaviček a výjimku pro Blazor ([SHR-0032](shared/SHR-0032-frontend-v-blazoru.md)) aplikace povoluje:

- `'unsafe-inline'` u stylů: aplikace zapisuje styly do atributu `style`;
- `blob:` u obrázků a médií: náhled ukazuje převedený obrázek a přílohu datové zprávy.

Výsledná CSP:

```
default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' blob:; media-src 'self' blob:; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'
```

- Obsah souboru nese místo CSP aplikace `sandbox; frame-ancestors 'none'`, ostatní hlavičky má
  stejné.
- API slouží jen originu aplikace (odvozený: frontend je týž proces):
  - CORS není nikde.
  - Přihlašovací cookie mají `SameSite=Strict`.
  - `CrossSiteWriteMiddleware` kontroluje zápisy do `/api/**` (každou metodu kromě GET, HEAD
    a OPTIONS) a každý požadavek na `/mcp`. S hlavičkou `Sec-Fetch-Site` projde jen hodnota
    `same-origin`. Bez ní musí `Origin` odpovídat schématu a hostiteli požadavku. Požadavek bez
    obou hlaviček projde, protože neposílá prohlížeč. Odmítnutý požadavek dostane 403.

Výjimky mají odvozený důvod.

## Zvažované alternativy

- **CORS pro jiný origin.** Frontend ho nepotřebuje
  ([EC-0003](EC-0003-jeden-proces-a-blazor-webassembly.md)).

## Důsledky

- Aplikaci nejde vložit do rámce ani hostovat na jiném originu než API.
- Odmítnutí neznámého hostitele podle `AllowedHosts` předchází celé pipeline a tyto hlavičky
  nenese.

## Zdroje

- [`SecurityHeadersMiddleware.cs`](../../src/EvilCase.Host/SecurityHeadersMiddleware.cs)
- [`CrossSiteWriteMiddleware.cs`](../../src/EvilCase.Host/CrossSiteWriteMiddleware.cs)
- [`Program.cs`](../../src/EvilCase.Host/Program.cs)
