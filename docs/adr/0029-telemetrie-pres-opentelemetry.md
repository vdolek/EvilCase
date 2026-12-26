# ADR-0029: Telemetrie jde přes OpenTelemetry a OTLP a nese identifikátory, ne obsah

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-25
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Log ani trasa nesmějí vynést obsah souborů, komentářů a spisů (SDD-002). Dřív server logoval
přes Serilog se sinkem pro Seq a prohlížeč posílal své logy na anonymní endpoint API
(PR #20, #32).

## Rozhodnutí

- Server loguje a trasuje přes `ILogger` a OpenTelemetry. Do konzole loguje vždy, mimo
  Development jako JSON.
- Logy a trasy vyváží přes OTLP, jen když prostředí nastaví `OTEL_EXPORTER_OTLP_ENDPOINT`.
  Každé nastavení exportéru jde ze standardních proměnných `OTEL_*`; repozitář žádný cíl nejmenuje.
- Trasují a logují se požadavky na `/api/**` a `/mcp`, jeden záznam na požadavek. Trasa nese
  databázové dotazy a odchozí volání; ověření podpisu na pozadí má trasu vlastní.
- Záznam nese `service.name` `evilcase` a prostředí v `deployment.environment.name`.
- Log i trasa nesou identifikátory, ne obsah. Query string se do nich nedostane.
- Co se loguje a jak se jmenují spany, určuje [ADR-0048](0048-co-se-loguje.md).
- Prohlížeč loguje jen do své konzole.

Důvod potvrdil vlastník: cíl telemetrie určuje prostředí standardními proměnnými a se sběrem
logů prohlížeče zmizel anonymní zápisový endpoint, jeho limit požadavků a knihovny, které ho
nesly.

## Zvažované alternativy

- **Serilog se sinkem pro Seq.** Nahradil ho PR #885.
- **Sběr logů prohlížeče přes API.** Odstranil ho PR #886.
- **Cíl exportu ve výchozím nastavení.** Každý klon posílal logy na jmenovaný server bez
  vyžádání (PR #189).

## Důsledky

- Chyba, která nastane jen v prohlížeči, se k serveru nedostane (PR #886).
- Bez nastaveného cíle zůstávají logy jen v konzoli.
- Logy jednoho požadavku spojuje trasa; korelační hlavičky požadavků zmizely (PR #886).
- Query string nese tajemství jednorázového odkazu na soubor, proto do trasy nesmí (PR #885).
- Metriky aplikace nevyváží.

## Zdroje

- PR #20, #32, #189, #885, #886
- [SDD-002](../sdd/sdd-002-logovani-a-observabilita.md)
- [`deploy/README.md`](../../deploy/README.md), oddíl Telemetrie
- [`src/EvilCase.Host/Program.cs`](../../src/EvilCase.Host/Program.cs)
