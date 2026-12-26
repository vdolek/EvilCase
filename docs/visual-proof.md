# Snímky obrazovky

Snímky nese jen pull request, který mění obrazovku. Jedna šířka 1440×900, přihlášený seedovaný
administrátor, aplikace spuštěná podle skillu run-app. Všechna data jsou syntetická.

- `.claude/skills/run-app/screenshots.mjs` je pořídí a skončí nenulovým kódem, když stránka vyhodila
  chybu. `EVILCASE_WIDTHS=1440,390` přidá mobilní šířku tam, kde se změna týká responzivního
  rozložení.

  ```bash
  PLAYWRIGHT_BROWSERS_PATH=/opt/pw-browsers /opt/node22/bin/node \
    .claude/skills/run-app/screenshots.mjs /tmp/shots/<issue> targets.json
  ```

  `targets.json` je seznam `{ name, path, file, wait?, steps?, fullPage? }`; krok je
  `{ click?, fill?: [selector, value], wait? }`. `EVILCASE_URL`, `EVILCASE_EMAIL`
  a `EVILCASE_PASSWORD` přepíšou výchozí hodnoty. Skript se rozšiřuje, druhý se nepíše.
- Playwright je v `/opt/node22/lib/node_modules/playwright`, jeho prohlížeče v `/opt/pw-browsers`.
  Nikdy nespouštět `playwright install`.

Obrázky nikdy nevstupují do diffu pull requestu. Leží na osiřelé větvi `docs/images` pod
`pull-request/<number>/` a ukládají se v tomto pořadí:

1. Snímky do `/tmp/shots/<issue>`. Nenulový kód znamená, že se nejdřív opraví obrazovka.
2. Pull request je otevřený, jeho popis bez obrázků.
3. `./.claude/skills/run-app/Push-EvilCaseImages.ps1 -PullRequest <n> -Path /tmp/shots/<issue>`
   je pushne a na stdout vypíše blok snímků do popisu, jeden řádek obrázku v markdownu na každý
   pushnutý soubor, s odkazem přes větev `docs/images`.
4. Blok se vloží beze změny pod nadpis `## Screenshots` v anglické části popisu, poslední oddíl
   před `Closes #`. Nic jiného v oddílu: žádné `<img>`, holá URL, popisek, odrážka ani odsazení.
5. Popis se přečte zpět a každá URL se stáhne. URL, která neodpoví 200, nebo řádek, který GitHub
   nevykreslil jako obrázek, znamenají, že se popis zapíše znovu ze souboru přes
   `gh pr edit --body-file`; nikdy nezůstane, jak je.
