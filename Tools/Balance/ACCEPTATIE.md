# Eerste meetafspraak voor TD-006

Vastgelegd vóór de eerste seedmeting, 13 november 2026. Dit is een voorlopige technische referentie, geen bewezen balans voor iedere verdediging.

- Synthetisch basis-01-bord, 8×6, één voorgeladen Paladin op (3,2), 30 gold, geen aankopen/bots.
- Seeds **1347 t/m 1362**, drie fights, vaste .1 s ticks. Voor deze spreidingsmeting 1000 levens en stopOnDeath=false, zodat nul levens de schadeverschillen niet afkapt. De normale test heeft 20 levens.
- Afgeronde fights stoppen op de klok; resterende vijanden worden niet verwijderd of uitgevochten. Rapport vermeldt welke monsters nog leven. Meet schade binnen hetzelfde tijdvenster, geen definitieve afhandeling van de laatste wave.
- Eerste fight: spreiding max-min maximaal **4 verloren levens**.
- Totale drie-fightperiode: spreiding max-min maximaal **8 verloren levens**.
- Ieder waveplan besteedt minstens **90%** van zijn budget, nooit meer dan 100%; een unitcap maakt het resultaat ongeldig als balansreferentie en moet zichtbaar worden gemeld.
- Verschillende seeds geven verschillende samenstelling/volgorde of spawnmomenten; dezelfde seed/configuratie geeft exact dezelfde JSON-uitkomst, ook met andere aantallen ticks per batch.
- Alle spelers krijgen hetzelfde computerplan per ronde. Shoprefreshes, bots en portaalrotaties veranderen het computerplan niet.

De dreigingskosten starten op Orc=10, Skeleton=8. Ze benaderen hun relatieve HP×snelheid, maar moeten op echt gevechtsgedrag worden getoetst. De budgetcurve start op 170 en groeit 35% per wave. Kosten nemen de werkelijk toegepaste soortgroei in HP/snelheid mee; de oude automatische frequentiegroei wordt bij budgetwaves niet ook toegepast.

Als de band niet gehaald wordt: resultaat rapporteren, samenstelling/spawnvariatie of dreigingskosten bijstellen en beide oude/nieuwe configuraties bewaren. De meetband niet achteraf stilzwijgend verruimen. Andere torens, kaarten, aankoopstrategieën en latere content vereisen nieuwe referenties.

## Eerste bijstelling

V1: identieke herhaalrun, budgetgebruik minimaal 95,6%, eerste-fightspreiding 3 (binnen 4), drie-fightspreiding **11** (buiten 8). Ruwe logs/configuraties bewaard in `artifacts/BalanceAcceptance-v1`.

V2 begrenst budgetaandeel per soort tot gewogen aandeel + 5 procentpunt (`compositionVariation=.05`). Bij twee gelijk gewogen types is dat maximaal 55% per type, behoudens ondeelbare unitkosten. Volgorde en spawnjitter blijven random. Meetband en seeds blijven gelijk.

V2 bleef buiten de band: eerste fight 6, totaal 11. Analyse van de werkelijke plannen liet nog lange clusters van één soort zien. V3 behoudt dezelfde budgetten/dreigingskosten en begrenst opeenvolgende gelijke types tot 2 zolang een ander passend type beschikbaar is. Resterende ondeelbare budgetruimte kan aan het einde nog een langere staart van één type opleveren. Ook deze wijziging houdt de meetband en seeds gelijk.

V3: eerste fight 5 en totaal 9, nog net buiten de oorspronkelijke band. V4 kiest `maxConsecutive=1` zolang een alternatief beschikbaar is en beperkt timingjitter tot 10% van een spawnslot. De kleine variatie zit dan vooral in de beginsoort, aantallen binnen het budget en timing; grote willekeurige clusters zijn voorlopig niet gewenst.

Naast de calibratieseeds toetsen we de uiteindelijke configuratie ook aan **2001 t/m 2016**, met dezelfde verdediging, duur en meetband. Deze tweede reeks is vooraf gekozen voordat die resultaten worden bekeken.

## Resultaat

V4 haalt de oorspronkelijke band zonder die te verruimen:

| Reeks | Eerste-fightspreiding | Drie-fightspreiding | Minimaal budgetgebruik | Herhaalrun identiek |
| --- | --- | --- | --- | --- |
| 1347–1362 (calibratie) | 2 levens | 4 levens | 95,8% | Ja |
| 2001–2016 (controle) | 2 levens | 6 levens | 95,8% | Ja |

Geen van deze runs raakte de unitcap. Ruwe resultaten, alle gebruikte scenario-/cataloguswaarden en Core-bronhash staan in `artifacts/BalanceAcceptance-v4` en `artifacts/BalanceAcceptance-holdout`. Samenvattingen van beide reeksen staan ook in `Tools/Balance/references`, zodat de referentie in Git blijft terwijl grote tijdelijke logs in artifacts blijven. Dit is geen claim over andere kaarten/verdedigingen of alle mogelijke seeds.
