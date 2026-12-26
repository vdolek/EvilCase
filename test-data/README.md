# Testovací data

Ručně sestavené popisy celých spisů ve tvaru, který později může skript převést na seed v SQL.
Nejde o kód ani o fixture, kterou čtou testy, ale o popis toho, jak vypadá jeden reálný spis, aby šel
doménový model ověřit proti skutečnosti dřív, než existuje jakýkoli import.

## Původ

`case-01-speeding.md` vznikl z jedné reálné složky spisu na disku vlastníka, přečtené jednou, jen pro
čtení, 2. srpna 2026. Složka se nezměnila a v repozitáři není.

Vešly se dva druhy faktů:

- **Z obsahu dokumentů.** Účastníci, čísla jednací, spisové značky, data a vlastní popis úkonu
  pocházejí z přečtených podání `.docx`: text říká, co dokument je, a proto jde o věcné zařazení, ne
  o čtení názvů.
- **Ze struktury složky.** Pořadová čísla, označení příloh a strom podřízených spisů. Příchozí
  dokumenty přicházejí jen jako PDF a text se z nich zde vytěžit nepodařilo, takže co příchozí úkon
  *je*, se vzalo z jeho názvu a je tak označené.

## Záměrně pseudonymizováno

Každá osoba, úřad, adresa, identifikátor a spisová značka je nahrazená stálým zástupným údajem.
`.claude/rules/github.md` drží reálný obsah spisů mimo tento repozitář, který je veřejný, a reálná
složka nese víc než údaje vlastníka: jmenuje úředníky a advokáta, kteří s ničím nesouhlasili.

Náhrada je v souboru jednotná, takže tvar, křížové odkazy i pořadí úkonů jsou přesně ty reálné.
Na struktuře se nic nezjednodušilo.

| Zástupný údaj | Znamená |
| --- | --- |
| `Ing. Petr Vzorek` | osobu, které spis patří |
| `Městský úřad Vzorov` | úřad prvního stupně |
| `Krajský úřad Vzorového kraje` | odvolací úřad |
| `Krajský soud ve Vzorově` | správní soud |
| `MUVZ/2025/…`, `KUVZ …/2025`, `10 A 1/2025` | čísla jednací a spisové značky |

## V aplikaci

`src/Business/EvilCase.Business/Seeding/SampleData.cs` je tento případ přepsaný do C# a
`SampleDataSeeder` ho zapisuje (SDD-017). Tyto soubory nic neparsuje: přepis je ruční a změna tady
se do něj promítá ručně. Úkony podřízených spisů jsou vymyšlené; tento soubor zapisuje jen jejich
počty.
