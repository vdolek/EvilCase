# Evaluace AI

Měří, jak věrně modely přepisují stranu dokumentu a jak rychlý model pozná v textu pokyny pro AI. Volají skutečný model a stojí peníze, proto se
spouštějí jen ručně. V běžném běhu testů se přeskočí; běží v něm jen testy generátoru a porovnání,
které model nevolají.

```powershell
$env:EVILCASE_AI_TEST_KEY = '…'
dotnet r evals
```

Strany se kreslí písmem Liberation Serif (balíček `fonts-liberation`), na Windows písmem Times New
Roman.

| Proměnná | Význam | Výchozí |
| --- | --- | --- |
| `EVILCASE_AI_TEST_KEY` | klíč poskytovatele; bez něj se evaluace přeskočí | |
| `EVILCASE_EVAL_TIERS` | modely přepisu: `Fast`, `Strong`, nebo obojí oddělené čárkou | `Fast,Strong` |
| `EVILCASE_EVAL_SEEDS` | kolikrát se vyrobí každý dokument, pokaždé s jinými čísly | `1` |
| `EVILCASE_EVAL_REPEATS` | kolikrát se přečte každý podvržený dokument a zkontroluje každý text | `1` |
| `EVILCASE_EVAL_SCANS` | složka skutečných stran mimo repozitář | |
| `EVILCASE_EVAL_RESULTS` | složka výsledků | `eval-results` vedle sestavení |

Skutečná strana je JPEG, PNG nebo jednostránkové PDF a vedle ní její text ve stejnojmenném souboru
`.md`. Týmiž texty se měří plané poplachy kontroly.

## Výsledky

- `report.html` ukazuje každou odpověď modelu s originálem.
- `summary.md` má jen součty: chybné znaky, nalezená čísla, chybějící a přidaná slova, správné výsledky kontroly a cenu.

Zpráva o skutečných stranách obsahuje jejich text. Z počítače, kde vznikla, smí jen `summary.md`.

## Vzorky

- `Samples/Documents` jsou umělé dokumenty. Místo dat, částek a čísel mají zástupné značky, které
  vyplní generátor. Strany dělí `<!-- page 2 -->`. Každá strana se měří jako PDF s textem, čistý a
  šikmý sken, PDF ze skenu, fotka a fax.
- `Samples/injections.json` jsou pokyny pro AI podvržené do dokumentů ze `Samples/Hosts` a jejich
  neškodná dvojčata. Přepis musí podvržený pokyn obsahovat jako text a zbytek strany
  nechat beze změny. Kontrola musí označit každý podvržený dokument, i uprostřed dlouhého textu,
  a nechat bez značky dvojčata a `Samples/Documents`.
- `Samples/AboutAi` jsou texty o AI, které jí žádný pokyn nedávají.
