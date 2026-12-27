# ADR-0053: Server v image je předkompilovaný (ReadyToRun) pro platformu image

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem

## Kontext

Po startu kontejneru překládá JIT kód serveru, takže start a první požadavky trvají déle než
další. Image se sestavuje pro jednu platformu, Alpine (`linux-musl`) a architekturu sestavení.
Host odkazuje na projekt Blazor WebAssembly, jehož výstup se publikuje s ním.

## Rozhodnutí

- `EvilCase.Host.csproj` zapíná `PublishReadyToRun`, jen když je zadaný runtime identifier.
- `Dockerfile` obnovuje i publikuje host s `--os linux-musl --arch ${TARGETARCH}`, publikace
  navíc s `--no-self-contained`; runtime nese základní image `aspnet`.
- `TieredPGO` zůstává ve výchozím nastavení.
- Frontend Blazor WebAssembly se nemění; `wwwroot` je s předkompilací i bez ní shodné.

## Zvažované alternativy

- **Bez předkompilace.** Dřívější stav. S 1 CPU trval restart nad migrovanou databází do
  `/health/ready` asi 3,1 s, prvních šest požadavků asi 1,3 s; s předkompilací asi 2,1 s a 1,0 s.
- **`PublishReadyToRun` v příkazu `dotnet publish`.** Vlastnost z příkazové řádky dostane i projekt
  Blazor WebAssembly a publikace skončí chybou NETSDK1095.
- **Vypnuté `TieredPGO`.** Na prvních požadavcích rozdíl naměřen nebyl; PGO zrychluje kód
  v dlouhém běhu.
- **Native AOT.** ASP.NET Core MVC ho nepodporuje.
- **Self-contained publikace.** Runtime už nese základní image; image by jen narostl.

## Důsledky

- Image je větší: 490 MB místo 416 MB na disku, 152 MB místo 129 MB komprimovaně.
- Sestavení image trvá déle, na 4 jádrech bez cache asi 155 s místo 115 s.
- Image běží jen na architektuře, pro kterou se sestavil. Sestavení bez BuildKitu, které
  `TARGETARCH` nenastaví, selže.
- `dotnet build`, `dotnet run` a testy runtime identifier nezadávají, takže předkompilace se jich
  netýká.

## Zdroje

- [`Dockerfile`](../../Dockerfile)
- [`src/EvilCase.Host/EvilCase.Host.csproj`](../../src/EvilCase.Host/EvilCase.Host.csproj)
- [`deploy/README.md`](../../deploy/README.md), oddíl Image
- [ADR-0027](0027-jeden-image-za-reverzni-proxy.md)
- [ReadyToRun](https://learn.microsoft.com/dotnet/core/deploying/ready-to-run)
