# ADR-0039: Dokumentace je česky, kód a historie gitu anglicky, texty na GitHubu anglicky i česky; text říká jen to, co platí

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Texty v repozitáři píší převážně AI agenti. Instrukce měly 747 řádků a jejich styl agent opakoval v
každém pull requestu (PR #229). Vizi a návrhové dokumenty čte a schvaluje vlastník. Česky byly
dosud jen texty UI, vize a SDD; commity, pull requesty, issues a ostatní dokumentace anglicky.

## Rozhodnutí

- Česky jsou dokumentace, ADR, SDD, vize a texty UI.
- Anglicky jsou kód s komentáři, zprávy commitů, názvy pull requestů, hlášení skriptů, názvy
  kroků workflow a instrukce pro AI (`CLAUDE.md`, `.claude/**`).
- Popis pull requestu, komentář, issue a každý další text na GitHubu je nejdřív anglicky a pod
  oddělovačem `---` totéž česky. Česká část popisu pull requestu začíná nadpisem s českým názvem.
- Stávající anglické texty se zatím nepřekládají; rozsah určí vlastník.
- Chat se řídí jazykem uživatele.
- Styl platí pro každý text: nejméně slov, která ještě drží; prosté oznamovací věty; co platí, ne
  proč; žádná vata, rekapitulace ani převyprávění diffu; ověření se hlásí výsledkem.
- Komentář v kódu má jeden až dva řádky a jen tam, kde to kód neřekne. Zdůvodnění patří do commitu.
- SDD říká produktové pravidlo nebo limit, ne implementaci. Každá jazyková část popisu pull requestu
  má nejvýše 1500 znaků.

Důvod stylu uvádí PR #229: agent přenášel styl instrukcí do každého pull requestu. Důvod jazyka
potvrdil vlastník: historie gitu a kód mají být anglicky, texty ke čtení při každodenní práci
i česky pro jeho pohodlí.

## Zvažované alternativy

- **Commity, pull requesty, issues a dokumentace anglicky.** Platilo do tohoto rozhodnutí; česky
  byly jen texty UI, vize (PR #145) a SDD (PR #270).
- **Vše česky, i commity a pull requesty.** Historie gitu a kód mají zůstat anglicky; důvod je
  výše.
- **Pravidla s odůvodněním a volným rozsahem.** PR #229 je zkrátil na to, co mění chování: pravidlo
  říká, co dělat, a končí.

## Důsledky

- `writing.md` dosud uvádí angličtinu pro vše commitované a pro každý zápis na GitHub. Jeho změnu
  i rozsah překladu stávajících textů určí vlastník; do té doby se stávající texty nepřekládají.
- České pojmy domény a anglické názvy v kódu spojuje slovník ve vizi a v SDD-007.
- ADR je jediné místo, kde text říká proč a co platilo dřív ([ADR-0038](0038-vize-sdd-a-adr.md)).
- Komentář, který jen opakuje kód, v repozitáři není (PR #487).

## Zdroje

- PR #143, #145, #229, #270, #487
- [`.claude/rules/writing.md`](../../.claude/rules/writing.md)
- [SDD](../sdd/README.md), [rejstřík ADR](README.md)
- [`.github/pull_request_template.md`](../../.github/pull_request_template.md)
