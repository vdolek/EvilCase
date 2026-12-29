# EC-0044: API klíč poskytovatele AI patří tenantovi a leží v databázi zašifrovaný klíčem nasazení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

AI asistent volá placené API poskytovatele. Klíč, strop a modely patří tenantovi a mění je jeho
správce v aplikaci, takže klíč nemůže být proměnná prostředí jako ostatní tajemství
([EC-0041](EC-0041-image-za-proxy-a-vyvojove-hodnoty.md)). Únik databáze nebo zálohy ho nesmí
prozradit.

## Rozhodnutí

- Klíč se šifruje AES-256-GCM z knihovny .NET s náhodným nonce. Přidružená data nesou tenanta:
  šifrovaný text přenesený do řádku jiného tenanta se neotevře.
- Šifrovací klíč nasazení je 32 bajtů v Base64 v proměnné
  `EvilBrains__EvilCase__Secrets__EncryptionKey`. Je povinný; bez platné hodnoty aplikace nenastartuje.
- Šifrovaný text má vlastní tabulku bez historie. Poslední čtyři znaky a datum uložení jsou
  v historizovaném nastavení.
- Celý klíč nevrátí žádná odpověď API ani export a nezapíše ho žádný log. Dá se jen nahradit nebo
  smazat.

## Zvažované alternativy

- **Klíč v proměnné prostředí.** Správce by ho neměnil v aplikaci a všichni tenanti by sdíleli jeden.
- **Nepovinný šifrovací klíč.** AI by šla zapnout jen v některých nasazeních a chyba nastavení by se
  ukázala až při ukládání klíče.
- **ASP.NET Core Data Protection.** Vlastní prstenec klíčů potřebuje další trvalé úložiště a zálohu;
  jeden klíč v prostředí se spravuje jako ostatní tajemství nasazení.

## Důsledky

- Nasazení musí mít proměnnou dřív než verzi aplikace, která ji vyžaduje.
- Po ztrátě nebo změně šifrovacího klíče správce každého tenanta vloží API klíč znovu.
- Záloha databáze bez šifrovacího klíče API klíč neobnoví.
- Kdo má databázi i prostředí nasazení, API klíč přečte. Škodu omezí limit útraty u poskytovatele.

## Zdroje

- Issue #964
- [`deploy/README.md`](../../deploy/README.md), oddíl Výměna klíčů a tokenů
- [`src/Business/EvilCase.Business/Secrets/`](../../src/Business/EvilCase.Business/Secrets/)
- [AesGcm](https://learn.microsoft.com/dotnet/api/system.security.cryptography.aesgcm)
