# ADR-0021: Podpisy a pečetě ověřuje server jen proti přibaleným certifikátům

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-10-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

Úkony nesou datové zprávy a podepsané soubory (p7m, p7s, PDF). `X509Chain` bere na Linuxu
mezilehlé certifikáty z úložišť hostitele a ze systémového balíku dřív než přibalené a žádný
přepínač politiky to nezastaví (PR #652).

## Rozhodnutí

- Pečeť datové zprávy i podpisy souborů p7m, p7s a PDF ověřuje server.
- Řetězec podpisu i časového razítka se staví jen z certifikátů přibalených v aplikaci:
  PostSignum, I.CA a eIdentity. Certifikáty ze souboru ani z úložiště hostitele autoritu neověří.
- Platnost se posuzuje k okamžiku kvalifikovaného časového razítka, bez razítka k dnešku.
- Odvolání se ověřuje online u vydávající autority; bez odpovědi podpis nelze ověřit.
- První průkazný výsledek se u verze souboru uloží a nemění. Nahraná verze se ověří na pozadí.

## Zvažované alternativy

- **`X509Chain` s úložištěm hostitele.** Cesta by vedla přes certifikát, který aplikace
  nepřibalila; cestu proto staví BouncyCastle jen z přibalených certifikátů (PR #650, #652).
- **Čtení podepisujících v prohlížeči, evropský seznam důvěryhodných služeb, žádné ověření
  odvolání.** SDD-012 volí server, tři české autority a online ověření. Zdroje důvod neuvádějí.

## Důsledky

- Nový certifikát autority znamená nové vydání aplikace.
- Nasazení potřebuje odchozí HTTP na adresy OCSP a CRL, které certifikáty jmenují; bez něj je
  každý podpis neověřitelný.
- Odvolání dál běží přes `X509Chain`. Mezilehlý certifikát hostitele, který zastíní přibalený,
  dá stav neznámý, ne neplatný (PR #652).
- Čtení podpisu zapisuje první výsledek, i když ho vyvolá token jen pro čtení (PR #873).

## Zdroje

- PR #643, #645, #648, #650, #652, #872, #873, #874, #876
- [SDD-012](../sdd/sdd-012-soubory.md), oddíly Podpis datové zprávy, Ověření podepsaného souboru,
  Podpisy v PDF, Ověření po nahrání a Rozhodnutí
- [`deploy/README.md`](../../deploy/README.md), oddíl Outbound network
- [`SignatureTrust.cs`](../../src/Business/EvilCase.Business/Files/Signatures/SignatureTrust.cs)
