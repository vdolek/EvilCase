# ADR-0018: Desktop je primární, denně používané obrazovky jsou plnohodnotné i na mobilu; aplikace na ploše nemá režim offline

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-11-03
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

PR #701 přepracoval rozhraní pod šířkou `lg` pro telefon a desktop nechal beze změny. PR #703
umožnil přidat aplikaci na plochu telefonu.

## Rozhodnutí

- Desktop je primární. Obrazovka používaná denně je plnohodnotná i na mobilu, ostatní se jen
  nesmí rozbít.
- Jediný breakpoint je `lg` (992 px); mobil je každá šířka pod ním, tablet včetně. Rozložení se
  podle šířky okna nevětví v C# ani v JavaScriptu.
- Na mobilu je menu ve spodní liště, seznam se neposouvá vodorovně a dotykový cíl má nejméně
  44 px.
- Aplikaci jde přidat na plochu telefonu jen z nabídky prohlížeče; sama instalaci nenabízí.
- Aplikace nemá service worker ani režim bez připojení a na zařízení nedrží žádná data.

Důvod potvrdil vlastník: mobil je druhé rozložení téže aplikace (PR #701 mění jen rozložení pod
`lg`). Přidání na plochu slouží k tomu, aby se aplikace na telefonu používala jako aplikace.
PR #703 uvádí, že aplikace na zařízení nic nedrží; bez dat v zařízení odpadá synchronizace
a obsah spisů nezůstává v telefonu.

## Zvažované alternativy

- **Menu na mobilu jako zásuvka.** SDD-016 volí spodní lištu. Zdroje důvod neuvádějí.
- **Režim bez připojení s daty v zařízení.** SDD-020 volí žádný. Zdroje důvod neuvádějí.
- **Tlačítko instalace v aplikaci.** SDD-020 volí jen nabídku prohlížeče. Zdroje důvod neuvádějí.

## Důsledky

- Bez připojení se aplikace neotevře.
- Na iOS se aplikace z plochy přihlašuje zvlášť, nezávisle na prohlížeči.
- Ikony pro plochu se při sestavení vykreslují z jediného zdroje `favicon.svg` (PR #793).

## Zdroje

- PR #701, #703, #793
- [SDD-016](../sdd/sdd-016-navigace-a-vzhled.md), oddíly Menu a vzhled a Rozhodnutí
- [SDD-020](../sdd/sdd-020-vzhled.md), oddíly Mobil, Aplikace na ploše a Rozhodnutí
- [`.claude/rules/app.md`](../../.claude/rules/app.md), [`docs/app-icons.md`](../app-icons.md)
