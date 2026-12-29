# EC-0043: Model volá jen modul `EvilCase.Ai` přes Microsoft.Extensions.AI a oficiální SDK poskytovatele

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

AI asistent bude přepisovat soubory, navrhovat zařazení, vést chat a psát podání. Každá z těchto
funkcí potřebuje model. Poskytovatel se časem může změnit a funkce se kvůli tomu přepisovat nemají.

## Rozhodnutí

- Funkce pracují s `IChatClient` z `Microsoft.Extensions.AI`.
- SDK poskytovatele zná jen `Common/EvilCase.Ai`, uzavřený modul za `IAiGateway`. Hlídá to test
  vrstvení. Modul nezná tenanta ani databázi; klíč a model dostane od volajícího.
- Každý poskytovatel má v modulu jednu implementaci. První je Anthropic přes oficiální balíček
  `Anthropic`.
- Ceník modelů je v `appsettings.json`. Model mimo ceník nejde zvolit ani zavolat.
- Volání se trasují podle standardu OpenTelemetry pro generativní AI: model a počty tokenů, nikdy text.
- Microsoft Agent Framework přijde až s chatem. Dřív ho žádná funkce nepotřebuje.

## Zvažované alternativy

- **SDK Anthropicu přímo ve funkcích.** Změna poskytovatele by zasáhla každou z nich.
- **Microsoft Agent Framework hned.** Řeší agenty s nástroji a konverzací; jednorázové volání ho
  nevyužije.
- **Ceny z API poskytovatele.** Anthropic pro ně API nemá.

## Důsledky

- Další poskytovatel je nová implementace v modulu, jeho modely v ceníku a hodnota enumerace.
- Nový model nebo nová cena znamená novou verzi aplikace, nebo přepsání nastavení proměnnou
  prostředí.
- Skutečné volání modelu ověřuje živý test, který se pouští jen ručně (SDD-003).

## Zdroje

- Issue #964
- [SDD-001](../sdd/sdd-001-architektura.md), oddíl Vrstvy
- [`src/Common/EvilCase.Ai/`](../../src/Common/EvilCase.Ai/)
- [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai),
  [SDK Anthropic pro C#](https://github.com/anthropics/anthropic-sdk-csharp),
  [ceník Anthropic](https://platform.claude.com/docs/en/about-claude/pricing)
