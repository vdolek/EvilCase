# EC-0024: Telemetrie pokrývá `/api/**`, `/mcp` a ověření podpisu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-25
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Log ani trasa nesmějí vynést obsah souborů, komentářů a spisů (SDD-002). Dřív server logoval
přes Serilog se sinkem pro Seq a prohlížeč posílal své logy na anonymní endpoint API
(PR #20, #32). Cestu logů určuje [SHR-0012](shared/SHR-0012-telemetrie-otlp.md), jejich obsah
[SHR-0017](shared/SHR-0017-co-se-loguje.md).

## Rozhodnutí

- Server loguje přes `ILogger` a OpenTelemetry.
- Trasují a logují se požadavky na `/api/**` a `/mcp`, jeden záznam na požadavek. Trasa nese
  databázové dotazy a odchozí volání; ověření podpisu na pozadí má trasu vlastní.
- `service.name` je `evilcase`.
- Query string se do logu ani trasy nedostane: nese tajemství jednorázového odkazu na soubor.
- Prohlížeč loguje jen do své konzole.
- Co EvilCase do záznamu přidává, říká [EC-0035](EC-0035-co-se-loguje.md).

Důvod potvrdil vlastník: se sběrem logů prohlížeče zmizel anonymní zápisový endpoint, jeho limit
požadavků a knihovny, které ho nesly.

## Zvažované alternativy

- **Serilog se sinkem pro Seq.** Nahradil ho PR #885.
- **Sběr logů prohlížeče přes API.** Odstranil ho PR #886.

## Důsledky

- Chyba, která nastane jen v prohlížeči, se k serveru nedostane (PR #886).
- Logy jednoho požadavku spojuje trasa; korelační hlavičky požadavků zmizely (PR #886).

## Zdroje

- PR #20, #32, #885, #886
- [SDD-002](../sdd/sdd-002-logovani-a-observabilita.md)
- [`deploy/README.md`](../../deploy/README.md), oddíl Telemetrie
- [`src/EvilCase.Host/Program.cs`](../../src/EvilCase.Host/Program.cs)
