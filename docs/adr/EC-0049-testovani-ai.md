# EC-0049: AI se v CI testuje se skriptovaným modelem, kvalita se měří ručně skutečným

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Odpověď modelu se mezi běhy liší, stojí peníze a potřebuje klíč. Běžný test s ní neumí rozhodnout,
jestli je kód v pořádku. Test bez modelu zase neřekne, jak dobře model přepisuje dokumenty a jestli
poslechne pokyn, který v dokumentu stojí.

## Rozhodnutí

- Testy v CI model nevolají. Zastupuje ho `ScriptedChatClient`, který vrací připravené odpovědi a
  chyby a drží přijaté požadavky.
- Kvalitu měří projekt `Tests/EvilCase.Evals` nad Microsoft.Extensions.AI.Evaluation. Posílá tytéž
  požadavky jako aplikace, přes `IAiGateway` a modely z nabídky aplikace.
- Výsledek počítá kód: chybné znaky, nalezená čísla, chybějící a přidaná slova, zachovaný podvržený
  pokyn. Model v roli hodnotitele se nepoužívá.
- Vzorky jsou umělé a kreslí je generátor v projektu evaluací knihovnou Magick.NET. Čísla v nich
  jsou náhodná podle semínka, takže je model nemůže uhodnout.
- Evaluace se spouští jen ručně: `dotnet r evals`, nebo workflow `AI evals`. Workflow má vlastní klíč
  v tajemství `AI_EVALS_ANTHROPIC_API_KEY` z pracovního prostoru s měsíčním limitem útraty.
- Skutečné dokumenty se měří jen mimo GitHub Actions, ze složky zadané proměnnou. Do repozitáře a
  do pull requestu jdou jen součty.

## Zvažované alternativy

- **Nahrané odpovědi modelu v CI.** Zastarají s každou změnou zadání a kvalitu neměří.
- **Pravidelný běh evaluací.** Stojí peníze, i když se nic nezměnilo.
- **Vlastní nástroj bez knihovny.** Knihovna dává úložiště výsledků a zprávu a má hodnocení modelem,
  které bude potřebovat chat.
- **Model v roli hodnotitele už pro přepis.** U přepisu je správná odpověď známá, porovná ji kód
  přesněji a zdarma.
- **Uložené obrázky vzorků.** Zvětšily by repozitář a jejich čísla by se neměnila.

## Důsledky

- Změna zadání nebo modelu nemá v CI nic, co by na horší kvalitu upozornilo. Evaluace po ní pustí
  ten, kdo ji dělá.
- Umělé strany jsou čitelnější než skutečné skeny. O kvalitě na skutečných dokumentech rozhoduje
  měření mimo repozitář.
- Workflow jde spustit, až když je ve větvi `master`.

## Zdroje

- [`EvilCase.Evals`](../../src/Tests/EvilCase.Evals/README.md),
  [`ai-evals.yml`](../../.github/workflows/ai-evals.yml),
  [`ScriptedChatClient.cs`](../../src/Tests/EvilCase.Tests/Ai/ScriptedChatClient.cs)
- issue #965
- [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/dotnet/ai/evaluation/libraries)
