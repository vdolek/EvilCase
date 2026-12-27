# ADR-0056: Aplikace slouží jen vlastnímu originu a posílá co nejpřísnější sadu bezpečnostních hlaviček

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Jeden proces obsluhuje API, MCP server i frontend (ADR-0004). Prohlížeč se přihlašuje cookie
(ADR-0019), takže o tom, co smí stránka načíst a kdo smí na API zapisovat, rozhoduje server.
Vlastník chce co nejpřísnější sadu hlaviček (potvrzený vlastníkem). Ostatní důvody níže jsou
odvozené.

## Rozhodnutí

Každou odpověď, chybovou také, host posílá s hlavičkami:

```
Content-Security-Policy: default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' blob:; media-src 'self' blob:; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Referrer-Policy: no-referrer
Cross-Origin-Opener-Policy: same-origin
Cross-Origin-Resource-Policy: same-origin
Permissions-Policy: accelerometer=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), hid=(), idle-detection=(), local-fonts=(), magnetometer=(), microphone=(), midi=(), payment=(), screen-wake-lock=(), serial=(), usb=(), xr-spatial-tracking=()
```

- CSP zakazuje vše, co žádná direktiva nepovolí, `object-src` a `frame-src` také. Výjimky mají
  tyto důvody (odvozený):
  - `'wasm-unsafe-eval'`: Blazor WebAssembly překládá svůj runtime;
  - `'unsafe-inline'` u stylů: aplikace zapisuje styly do atributu `style`;
  - `blob:` u obrázků a médií: náhled ukazuje převedený obrázek a přílohu datové zprávy.
- Obsah souboru nese místo CSP aplikace `sandbox; frame-ancestors 'none'`, ostatní hlavičky má
  stejné.
- `Strict-Transport-Security` posílá jen reverzní proxy.
- V Developmentu je `/scalar` bez těchto hlaviček, protože Scalar by CSP zablokovala.
- API slouží jen originu aplikace (odvozený: frontend je týž proces):
  - CORS není nikde.
  - Přihlašovací cookie mají `SameSite=Strict`.
  - `CrossSiteWriteMiddleware` kontroluje zápisy do `/api/**` (každou metodu kromě GET, HEAD
    a OPTIONS) a každý požadavek na `/mcp`. S hlavičkou `Sec-Fetch-Site` projde jen hodnota
    `same-origin`. Bez ní musí `Origin` odpovídat schématu a hostiteli požadavku. Požadavek bez
    obou hlaviček projde, protože neposílá prohlížeč. Odmítnutý požadavek dostane 403.

## Zvažované alternativy

- **Dřívější sada.** `default-src 'self'` s `object-src 'none'`, `Permissions-Policy` jen pro
  kameru, mikrofon a polohu, bez `Cross-Origin-Opener-Policy` a `Cross-Origin-Resource-Policy`.
  Nebyla nejpřísnější: co direktiva nejmenovala, směl načíst vlastní origin.
- **`Strict-Transport-Security` z hostu.** Dřívější stav: host ji posílal mimo Development. TLS
  ukončuje proxy (ADR-0027), takže hlavička patří k ní (odvozený).
- **CORS pro jiný origin.** Frontend ho nepotřebuje (ADR-0004).

## Důsledky

- Nový druh zdroje, rámec nebo cizí origin vyžaduje změnu CSP; prohlížeč ho jinak zablokuje.
- Aplikaci nejde vložit do rámce ani hostovat na jiném originu než API.
- Nasazení potřebuje proxy, která posílá `Strict-Transport-Security`.
- Odmítnutí neznámého hostitele podle `AllowedHosts` předchází celé pipeline a tyto hlavičky
  nenese.

## Zdroje

- [`SecurityHeadersMiddleware.cs`](../../src/EvilCase.Host/SecurityHeadersMiddleware.cs)
- [`CrossSiteWriteMiddleware.cs`](../../src/EvilCase.Host/CrossSiteWriteMiddleware.cs)
- [`Program.cs`](../../src/EvilCase.Host/Program.cs)
- [ADR-0019](0019-prihlaseni-cookie-a-rotujici-refresh-token.md)
- [`deploy/README.md`](../../deploy/README.md)
- [MDN: Content-Security-Policy](https://developer.mozilla.org/docs/Web/HTTP/Headers/Content-Security-Policy)
