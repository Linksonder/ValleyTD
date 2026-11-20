# TD-002 — voorstel voor de eerste speelbare versie

13 november 2026. **Ontwerpvoorstel, geen geïmplementeerde of volledig goedgekeurde spelregels.**

Actueel besluit 14 november: Offense en monsteraankopen uitsluitend tijdens Fight; Build/Rest alleen Defense. Zie het laatste besluit onderaan; eerdere Build/Rest-summonplannen zijn vervallen.

Dit document vult de open vragen uit PLAN_EN_TICKETS.md concreet in. Bestaande afspraken en nieuwe voorstellen staan apart. Waarden zijn startwaarden voor testen, geen claim van goede balans. De onderliggende inventaris staat in GAMEPLAY_INVENTARIS.md.

## Richting uit het gesprek

- Beide modi krijgen steeds sterkere, gevarieerde computerwaves en een monstershop.
- Solo: zoveel mogelijk waves overleven. Gekochte monsters vallen jezelf eenmalig aan; geen herhaling in volgende waves.
- Multiplayer: laatste overlevende wint. Aankopen sturen een eenmalige aanval en verhogen je blijvende income.
- Income wordt bij fightstart uitgekeerd. Buildaankopen worden over de komende fight verdeeld; combatsummons verschijnen direct.
- Monsters én het nog te inventariseren dierenpack zijn mogelijke cataloguscontent. Upgrades komen later.

## V01/V02 — rondes en overleven (richting bevestigd)

Gebruiker bevestigde: **niet wachten tot een wave is uitgevochten**. Monsters blijven bewegen en torens blijven schieten tijdens de volgende bouwfase. Herhaal **Build → Overgang → Fight → Build** volgens de klok. Duur en de korte overgang hieronder zijn nog testvoorstellen.

| Deel | Eerste testwaarde | Wat gebeurt er? |
| --- | --- | --- |
| Build | 20 seconden | Torens bouwen, shoprefresh en monsters kopen; vijanden uit eerdere waves blijven actief. |
| Overgang | 3 seconden | Aankopen gepauzeerd; plannen vastzetten; geen income-uitbetaling. Bestaande monsters en torens blijven actief. Solo gebruikt dezelfde korte countdown. |
| Fight/spawntijd | 25 seconden | Computerwave en geplande aankopen spawnen. Torens bouwen en refresh blijven mogelijk. Nieuwe monsteraankopen spawnen direct. |

Multiplayer gebruikt een gezamenlijke klok. Na de vaste fightduur begint de volgende Build, ongeacht resterende vijanden. Geen vijanden wissen aan het ronde-einde; oude en nieuwe waves kunnen tegelijk op dezelfde board leven. Een vastgelopen route is een fout om te diagnosticeren.

Bevestigde scoreafspraak: iedere afgeronde fightfase die je overleeft telt als één behaalde wave, ook met nog levende monsters. Sterven tijdens fight 6 geeft score 5; sterven in de Build na fight 6 geeft score 6. Voorstel voor exact gelijktijdig fight-einde en fatale schade: verwerk eerst de laatste combattick en overleving, daarna de score; die fatale tick telt niet als overleefde wave.

Het huidige doorvechten buiten Combat blijft dus behouden. Voorstel: de huidige Rest wordt de terugkerende Build; geen extra wachttijd om vijanden op te ruimen. Technische enums mogen later veranderen, maar niet een tweede verborgen koopfase introduceren.

## V03/V04/V05 — singleplayermonsters (bijgesteld 14 november 2026)

Vastgesteld: iedere aankoop roept het monster één keer op voor die ronde. Geen blijvende aankooplijst, herhaling in volgende waves of terugkerend investeringsrendement.

- Build/Rest: FIFO-wachtrij voor de komende fight.
- Fight: prioriteitswachtrij; vrijwel directe spawn zodra de ingang ruimte heeft.
- PortalRotation: geen unit- of torenaankopen.
- Gewone catalogusstats, killgold en doorloopschade blijven gelden. Geen aparte investeringsbeloning vastgesteld.
- Eenmalig oproepen verandert de algemene regel niet dat levende monsters tussen fases blijven doorvechten.

Dit vervangt het eerdere voorstel met terugkerende monsters en terugverdientijden. Zie TD-007 voor de actuele uitvoerscope.

## V06 — multiplayerdoel (voorstel)

Behoud de bestaande portaalring, zonder vrije doelkeuze in de eerste versie. Bepaal en toon het doel **bij het begin van Build**. Het blijft gedurende die ronde gelijk. De overgang van 3 seconden toont dus het al bekende doel, geen onverwachte nieuwe tegenstander ná het kopen.

Iedere betaalde aanval bewaart het doel bij aankoop. Een buildaankoop voor B gaat naar B; een combatsummon ook. Geen verplaatsing van reeds levende monsters. Na eliminatie geldt de regeling hieronder; tijdens de resterende ronde niet onverwacht naar een andere speler omleiden.

Buildaankopen worden bij fightstart in aankoopvolgorde verdeeld over het spawnvenster. Voor N exemplaren en duur T: spawn op `i * T / N`, met i van 0 tot N-1. Meerdere types behouden hun aankoopvolgorde. Een nieuw combatsummon verandert dit plan niet. Automatische waves hebben hun eigen plan.

## V07 — income en fasegrenzen (voorstel)

Iedere actieve speler start met persoonlijke basisincome 5. Multiplayeraankopen verhogen deze meteen met het catalogusbedrag; er is uitsluitend bij fightstart een uitbetaling. Solo krijgt alleen de basisincome, naast zijn killbeloningen.

Voorbeeld: 30 startgold, income 5, één multiplayeraankoop van 5 met +1 income in Build: gold wordt 25, income 6. Bij de komende fightstart wordt gold 31. Dezelfde aankoop tijdens Fight geeft nu geen income-uitbetaling; de eerste +1 komt bij de volgende fightstart. De directe +1 in de incomeweergave betekent dus niet direct +1 besteedbaar gold.

Voorstel voor vaste tickvolgorde:

1. Verwerk verschuldigde faseovergangen. Bij fightstart: leg rondeplannen vast en betaal iedere actieve speler exact eenmaal zijn huidige income.
2. Verwerk commands in host-ontvangstvolgorde, met een oplopend sequence-nummer. Valideer fase, saldo en actieve status op het moment van uitvoeren. Een te laat buildcommand wordt niet teruggedateerd.
3. Verwerk verschuldigde geplande spawns en directe combatsummons, daarna beweging/combat voor deze vaste tick.
4. Verzamel alle eliminaties van deze tick en bepaal daarna de uitslag en eventuele afgeronde-wave-score. Een fight-eindegrens wordt pas voor score definitief na de laatste tick van die fight; schade aan die grens mag niet door de fasewissel worden overgeslagen. Rondevoortgang wacht nooit op lege boards.

Een command dat precies op de fightstarttick verwerkt wordt, is dus een fightaankoop: de uitbetaling is al gebeurd. UI-countdowns zijn informatief; de hosttick bepaalt de uitkomst. Commands in Overgang worden geweigerd zonder betaling. Dubbel bezorgde netwerkcommands mogen geen tweede transactie worden; sequence-validatie hoort bij implementatie, niet alleen een extra income-call.

Voor onmiddellijke summons betekent “direct” de eerstvolgende geaccepteerde simulatietick, zonder extra summoninterval. Netwerk- en rendertijd blijven bestaan.

## V08 — verliezen en einduitslag (voorstel)

- Nul levens = uitgeschakeld. Levens worden op nul begrensd. Geen aankopen, income, nieuwe automatische spawns of botbeslissingen meer voor die speler.
- Verwerk alle boards voor dezelfde tick voordat een winnaar wordt gekozen. Eén overlevende = winnaar; nul overlevenden = gelijkspel. Niet de boardvolgorde laten bepalen wie wint.
- Levende monsters op een uitgeschakelde board worden uit die board verwijderd: die board doet niet meer mee.
- Reeds gespawnde aanvallen van een uitgeschakelde aanvaller blijven op nog actieve tegenstanders leven.
- Betaalde, nog niet gespawnde aanvallen van die aanvaller blijven volgens plan doorgaan naar hun nog levende doel. De investering verdwijnt niet doordat de aanvaller verliest.
- Aanvallen naar een inmiddels uitgeschakeld doel vervallen zonder refund of omleiding. Nieuwe aankopen naar dat doel zijn voor de rest van deze ronde niet mogelijk. Volgende Build maakt een nieuwe ring met de overlevenden.
- Zodra een winnaar/gelijkspel is vastgesteld stopt de hele match; nog geplande aanvallen wijzigen de uitslag niet meer.

## V09/V10 — voorlopige testinstellingen

Nog geen onderbouwde streefscore voor beginners/experts. Eerst determinisme en geldstromen meten; daarna in TD-011 een gewenste speelduur kiezen op basis van playtests.

Voor de eerste twee-typesintegratie: OrcAnimated en Skeleton zonder bijzondere abilities. Catalogus ondersteunt beide modi met eigen prijs/beloning; alle overige monsters en dieren komen via TD-016/TD-017. Voor debugtests beide types vanaf wave 1 beschikbaar; normale shop-unlocks nog niet vastgesteld. Geen schijnbaar definitieve dierrollen afleiden uit uiterlijk.

Computerwaves: hetzelfde basisplan voor alle actieve multiplayerboards in dezelfde ronde; verschillen ontstaan door spelerverdediging en betaalde aanvallen. Begin met de bestaande orcgroei als regressie-instelling. Een toekomstige budgetgenerator vervangt dit groeimodel expliciet; niet tegelijk budget, aantallen, HP én snelheid onbedoeld vermenigvuldigen.

## Vast referentiescenario: basis-01 / versie 1 (voorstel)

Een synthetische, volledig gespecificeerde map voorkomt dat een gewijzigde Unityscene ongemerkt resultaten verandert. Het JSON-bestand `Tools/Balance/scenarios/basis-01.json` is een **nog niet aangesloten specificatie**, geen bestaande runner of geslaagde simulatie.

- Raster 8 × 6, x 0–7, y 0–5. Celvolgorde eerst x, dan y. Positie `(1.5*x, 0, sqrt(3)*(y + (x modulo 2)*0.5))`; buurregels uit BoardDefinition.
- Alle cellen hoogte 1, geen rivier. Spawn (0,0), doel (7,5). Eén Paladin op (3,2), hoogte 2; alle overige cellen zonder toren. De voorgeladen toren kost in dit testsnapshot geen gold en geldt voor iedere vergeleken strategie gelijk.
- Seed 1347; vaste tick .1 s; startwave 1; 30 gold, 20 levens; basisincome 5. Toren 10, ophogen 5, refresh 5. Baseline gebruikt geen bots en geen aankopen.
- Draai solo en, voor parity, twee identieke boards zonder bots. Maximaal 10 afgeronde waves of eerder match/run-einde. Alle seeds/streams, configuratieversie en afsluitreden loggen.
- Eerste regressiewave: Orc, HP 50, snelheid .9, gewone killbeloning 1, lekschade 1. Spawns op 0, 1.5, 3, …, 24 seconden: 17 stuks. Vanaf ronde 2 bestaande groeifactor 1.15 voor HP/snelheid/frequentie, tot TD-006 bewust de curve vervangt. Round-HP afronding volgt Mathf.RoundToInt.
- Eindscore/geld/levens nog **niet gemeten**. De eerste correcte runner legt de referentie vast; nu geen verzonnen doelscore invullen.

Aanvullende transactiescenario's uit dezelfde startsnapshot:

| Variant | Actie | Controleerbare verwachting |
| --- | --- | --- |
| mp-build | Speler 0 koopt één test-Orc voor 5/+1 income op Build+1 s | Direct 25 gold/6 income; fightstart 31 gold vóór kills. |
| mp-fight | Zelfde aankoop op Fight+1 s | Fightstart eerst 35 gold, aankoop daarna 30 vóór kills; extra income pas volgende ronde. |
| solo-build | Eén test-Orc voor 5/2 killgold op Build+1 s | Eén extra exemplaar in de komende fight, geen herhaling en geen persoonlijke incomegroei. |
| solo-fight | Zelfde aankoop op Fight+1 s | Eén onmiddellijke spawn, geen tweede geplande kopie in diezelfde ronde. |
| grens | Command op exacte fightstarttick | Eerst uitbetaling, daarna fightaankoop; één afschrijving en één spawn. |
| eliminatie | Twee boards op één leven; elk één doorloper in dezelfde tick | Gelijkspel, onafhankelijk van boardverwerkingsvolgorde. |

Goldverwachtingen zijn transactiemomenten vóór killopbrengsten; zet combat uit of neem een eventcheckpoint om die verwachting geïsoleerd te controleren. De volledige combatrun gebruikt ongewijzigde gevechtsregels.

## Ontwerpkeuzes om nu te bespreken

Rondedoorloop en score zijn inmiddels bevestigd: niet uitvechten en iedere overleefde afgeronde fight telt. Nog te bespreken: in solo voorlopig alleen killgold uit aankopen en geen verkoop; het portaaldoel al vóór aankopen tonen. De rest van dit document werkt bijbehorende grensgevallen uit. Niet-bevestigde regels blijven voorstellen; afhankelijke gameplaytickets blijven backlog.

Technische catalogusvoorbereiding kan wel: TD-003 krijgt een beperkte fase zonder wijziging van timing, economie of normale spawnkeuzes. Daarmee hoeft discussie over deze regels onafhankelijk datamodelwerk niet te blokkeren.

## Uitvoering TD-009/TD-010 — 14 november 2026

De multiplayerregels hierboven zijn nu uitgevoerd met deze concrete keuzes:
Rest is de terugkerende bouwpauze; daar begint de nieuwe portaalring voor de
volgende fight. Orders bewaren het getoonde doel bij aankoop. Basisincome komt
uit roundIncome; de eerste Orc-offer kost 3 gold en geeft +1 blijvende income.
Uitbetaling uitsluitend bij Combat-start. Commands gelden voor de actuele
hostfase; dubbel bezorgde netwerkcommands worden via sequence geweigerd.
De eliminatie- en uitslagregels uit V08 gelden; solo-einde/highscore blijft TD-008.

## Nieuw besluit: Offense / Defense — 14 november 2026

Dit vervangt alle eerdere Build/Rest-monsteraankopen in dit voorstel: monsters
kopen kan alleen tijdens Fight. Build/Rest is voor torens en upgrades; PortalRotation
blokkeert beide. Defense toont eigen bord en torenshop; Offense toont het huidige
portaaldoel met een herhaalbare monsterkaartenshop. Aan het fight-einde of bij verlies
van het doel keert Offense automatisch terug naar Defense. Alle 16 creatures zijn
voorlopig beschikbaar; in solo valt een aankoop het eigen bord eenmalig aan zonder
permanente income. Multiplayeraankopen behouden permanente income vanaf de volgende
fightstart. Levend gespawnde monsters blijven tussen fases doorvechten.
