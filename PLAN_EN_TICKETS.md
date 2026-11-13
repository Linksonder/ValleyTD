# Valley TD — plan en tickets

Bijgewerkt: 13 november 2026.

> Het live ticketbord staat nu in `Tools/mini-jira`. Start met `npm start` vanuit die map. De Markdown-stories in `Tools/mini-jira/tickets` zijn vanaf nu leidend voor ticketstatus en uitvoering; het ticketoverzicht hieronder is het oorspronkelijke plan. Dit document blijft de bron voor spelrichting en open ontwerpvragen. Zie `Tools/mini-jira/README.md` voor gebruik.

## Samenwerking

Dit document is het centrale overzicht voor de volgende gameplaystappen. We houden het lokaal in Markdown: makkelijk te lezen, te wijzigen en mee te nemen naar een volgende chat. Een lokaal Jira is pas nodig als dit overzicht onhandig wordt.

- De gebruiker blijft brainstormen; nieuwe ideeën komen bij de ideeën of open vragen, of worden concrete tickets.
- Bij “pak het volgende ticket” kiest de agent het eerste uitvoerbare ticket met status **Klaar**, rekening houdend met afhankelijkheden.
- Eén implementatieticket tegelijk. Een groot ticket eerst opsplitsen in zelfstandig controleerbare stappen.
- Voor uitvoering relevante code en projectinstructies lezen; dit document is geen vervanging voor codeonderzoek.
- Tijdens uitvoering status **Bezig**; na implementatie en passende verificatie **Afgerond**. Noteer kort wijzigingen, controles en beperkingen.
- Als een ontwerpkeuze uitvoering blokkeert: benoem de concrete keuze en werk waar mogelijk verder aan onafhankelijk werk. Neem geen onbevestigde spelregel stilzwijgend over.
- Nieuwe brainstorm tijdens uitvoering wordt verwerkt zonder het lopende ticket automatisch uit te breiden. Een expliciete koerswijziging van de gebruiker gaat voor.
- Afgeronde tickets behouden hun ID. Nieuwe tickets krijgen een nieuw ID; prioriteiten mogen veranderen.
- Er draait geen achtergrondwerker: een volgende opdracht in de chat start het volgende werk. Dit document bewaart de overdracht tussen sessies.

Statussen: **Idee**, **Uitwerken**, **Klaar**, **Bezig**, **Geblokkeerd**, **Afgerond**.

## Gewenste spelervaring

Een tower defense waarin directe verdediging concurreert met investeren in toekomstige opbrengst. Spelers moeten kunnen experimenteren, risico nemen en reageren op verschillende monsters.

### Besproken richting

- Beide modi krijgen automatisch gestuurde computerwaves die steeds sterker worden.
- Waves variëren in samenstelling, met ongeveer vergelijkbare moeilijkheid op hetzelfde niveau. Alleen gelijke totale HP is hiervoor onvoldoende.
- Alle monsters uit het beschikbare monster pack zijn het gewenste uiteindelijke vertrekpunt; eerst inventariseren welke assets en animaties werkelijk aanwezig zijn.
- Singleplayer: zoveel mogelijk waves overleven; het aantal volledig overleefde waves bepaalt de highscore.
- Multiplayer: als laatste speler overblijven. Monsters sturen helpt zwaktes van tegenstanders uit te buiten.
- Beide modi hebben een monstershop. Singleplayer koopt extra tegenstand voor zichzelf; multiplayer koopt aanvallen op andere spelers.
- Singleplayer: gekochte monsters keren elke wave terug en kunnen extra geld of upgrades opleveren. Exacte beloningen moeten nog worden bepaald.
- Multiplayer: een aankoop stuurt volgens het oorspronkelijke idee één monster en verhoogt blijvend het passive income.
- Passive income wordt bij de start van de fight uitgekeerd. De precieze afhandeling rond fasegrenzen moet expliciet worden vastgelegd.
- Multiplayer: aankopen in build worden voor de komende fight ingepland en over die fight verspreid; aankopen tijdens fight spawnen direct.
- Singleplayer mag als richting veel of al het geld in monsters investeren. De benodigde verdediging moet het risico vormen; een aankooplimiet is nog geen vastgestelde regel.
- Prijzen en opbrengsten uit de brainstorm zijn voorbeelden, geen definitieve balanswaarden.

### Voorstellen die nog geen vast besluit zijn

- Singleplayerbeloning alleen bij het doden van het gekochte monster.
- Een upgradeshop met een klein willekeurig aanbod tijdens build, met permanente upgrades voor die run.
- Economie-upgrades, directe torenkracht en specialisaties als verschillende upgradecategorieën.
- Upgrades ook in multiplayer: voorlopig later onderzoeken.
- Nieuwe monsters eerst met eenvoudige rollen invoeren; bijzondere abilities pas toevoegen als ze een nuttige keuze opleveren.

## Aansluiting op de bestaande game

Bron: `Assets/Multiplayer/README.md`, gelezen op 13 november 2026. Dit is documentatie, nog geen verificatie van de actuele implementatie.

- Er bestaat een centrale matchsimulatie voor lokale bots en netwerkspel; de host beheert gameplay.
- Huidige fasen: Build → PortalRotation → Combat → Rest. Monsters blijven ook buiten Combat bewegen en torens blijven schieten.
- Huidige aankopen mogen in meerdere fasen; dit verschilt van de vereenvoudigde build/fight-beschrijving.
- Er bestaan automatische orcwaves, summons, groei per ronde en vaste ronde-income.
- De documentatie noemt levens op nul zonder uitschakeling, ten behoeve van testen. Echte eindcondities moeten dus worden onderzocht.
- Er zijn al bots en instelbare matchregels. Hergebruik die basis voor tests waar mogelijk.
- Bestaande visuele taken blijven in `STIJL_TODO.md`. `PROJECT_NOTITIES.md` bevat oudere wereldbouwcontext en is geen actuele gameplayroadmap.

## Open ontwerpvragen

| ID | Vraag | Nodig voor |
| --- | --- | --- |
| V01 | Hoe vertalen we build/fight naar PortalRotation en Rest? Wat gebeurt met monsters die nog leven aan het ronde-einde? | Fasen, waveafronding en score |
| V02 | Wat telt als overleefde wave: afgelopen spawntijd, alle vijanden verwerkt, of een andere grens? | Highscore en terugkerende monsters |
| V03 | Geeft singleplayer extra killgold, passive income, upgrades, of een combinatie? Wat gebeurt bij doorlopen? | Singleplayereconomie |
| V04 | Wanneer begint een singleplayeraankoop en wat gebeurt bij een aankoop tijdens fight? Telt die direct én volgende rondes? | Singleplayershop |
| V05 | Kan een speler terugkerende monsters ooit verwijderen/verkopen? Hoe schalen ze mee met latere waves? | Blijvend risico en rendement |
| V06 | Wie valt een multiplayeraankoop aan: huidig portaaldoel of gekozen speler? Wordt het doel bij aankoop of spawn vastgelegd? | Multiplayeraanvallen |
| V07 | Telt income uit buildaankopen al mee bij de direct volgende fightstart? Welke volgorde geldt voor aankoop en uitbetaling op dezelfde tick? | Betrouwbare economie |
| V08 | Hoe eindigt multiplayer bij gelijktijdige uitschakeling, en wat gebeurt met vijanden en geplande aanvallen van uitgeschakelde spelers? | Laatste overlevende |
| V09 | Wat is de eerste gewenste speelduur/moeilijkheid voor een beginnende en ervaren speler? | Referentiebalans |
| V10 | Wanneer krijgt een speler toegang tot sterkere monsters, en hebben beide modi dezelfde catalogus maar eigen prijzen/beloningen? | Shopprogressie |

Beslis vragen wanneer hun ticket eraan toe is; niet alles hoeft vooraf vast te liggen.

## Aanpak en volgorde

1. **Inventariseren:** huidige code, monsters en verschillen met het gewenste ontwerp begrijpen.
2. **Meetbaar maken:** centrale configuratie, reproduceerbare scenario's en resultatenregistratie.
3. **Waves en monsters:** catalogus en gevarieerde computerwaves in beide modi.
4. **Speelbare singleplayerlus:** eigen monsters kopen, risico/opbrengst en highscore.
5. **Speelbare multiplayerlus:** offensieve aankopen, income, timing en uitschakeling.
6. **Balanceren:** vaste referenties en meerdere seeds; vervolgens geautomatiseerde strategieën.
7. **Verdiepen:** upgrades, abilities en verdere content op basis van wat de tests leren.

Begin met een kleine volledig werkende selectie monsters om de integratie te bewijzen, breid daarna uit naar het hele pack. Het uiteindelijke contentdoel blijft alle bruikbare monsters.

## Ticketoverzicht

| ID | Ticket | Status | Afhankelijk van |
| --- | --- | --- | --- |
| TD-001 | Gameplaycode en monster pack inventariseren | Klaar | — |
| TD-002 | Eerste spelregels en referentiescenario vastleggen | Uitwerken | TD-001 |
| TD-003 | Centrale monster- en balansconfiguratie | Uitwerken | TD-001, TD-002 |
| TD-004 | Reproduceerbare wave-testmodus en resultatenlog | Uitwerken | TD-001, TD-003 |
| TD-005 | Monstercatalogus aansluiten op simulatie en weergave | Uitwerken | TD-003 |
| TD-006 | Computerwaves met begrensde variatie | Uitwerken | TD-002, TD-004, TD-005 |
| TD-007 | Singleplayer: terugkerende monsteraankopen | Uitwerken | TD-002, TD-005, TD-006 |
| TD-008 | Singleplayer: einde run en highscore | Uitwerken | TD-002, TD-006 |
| TD-009 | Multiplayer: offensieve shop en passive income | Uitwerken | TD-002, TD-005, TD-006 |
| TD-010 | Multiplayer: uitschakeling en winnaar | Uitwerken | TD-002, TD-009 |
| TD-011 | Eerste balancepass met vaste referenties | Uitwerken | TD-004, TD-007, TD-008, TD-009, TD-010 |
| TD-012 | Geautomatiseerde strategieën en batchsimulaties | Idee | TD-011 |
| TD-013 | Singleplayer-upgradeshop en combinaties | Idee | TD-011 |
| TD-014 | Upgrades in multiplayer onderzoeken | Idee | TD-009, TD-013 |

## Tickets — uitwerking

### TD-001 — Gameplaycode en monster pack inventariseren

Doel: een betrouwbaar technisch vertrekpunt en kleine vervolgopdrachten, zonder gameplay te veranderen.

Gereed wanneer:

- Actuele locaties van solo/multiplayer, waves, fasen, gold, monsters, shops, bots en bestaande tests zijn vastgelegd.
- Alle unieke monsters uit het pack zijn opgesomd, met bruikbare prefabs, animaties en eventuele ontbrekende onderdelen; varianten zijn herkenbaar onderscheiden.
- Verschillen tussen huidige code, README en besproken richting zijn beschreven.
- Hergebruik van de centrale simulatie voor singleplayer en balancetests is beoordeeld.
- TD-002 t/m TD-006 zijn op basis daarvan aangescherpt en waar nodig opgesplitst. Het eerstvolgende uitvoerbare ticket staat op Klaar.

Verificatie: inventaris koppelen aan concrete bestanden; nog geen implementatie of grote refactor.

### TD-002 — Eerste spelregels en referentiescenario vastleggen

Doel: voldoende besluiten nemen voor één speelbare basisversie.

Gereed wanneer: V01–V08 zijn beantwoord voor de eerste versie, de transactievolgorde rond fightstart is expliciet en er één reproduceerbaar scenario met startgeld, levens, map, torens en seed bestaat. Open keuzes over latere verdieping mogen blijven staan.

### TD-003 — Centrale monster- en balansconfiguratie

Doel: waarden op één plek aanpassen zonder afwijkende kopieën in game en rekentabel.

Gereed wanneer: stabiele monster-ID's, stats, prijzen, beloningen en wavegroei configureerbaar zijn; modusverschillen expliciet zijn; ongeldige waarden worden gesignaleerd; bestaande orcfunctionaliteit blijft werken. De opslagvorm kiezen na TD-001. Een eventuele tabel/export wordt van deze bron afgeleid.

### TD-004 — Reproduceerbare wave-testmodus en resultatenlog

Doel: snel dezelfde gameplay vóór en na een balanswijziging vergelijken.

Gereed wanneer: startwave, seed, geld en verdediging instelbaar zijn; scenario's herhaalbaar en versneld uitvoerbaar zijn; per wave aankopen, goldbronnen/-uitgaven, kills per type/herkomst, doorgelopen monsters, levens en score worden geregistreerd. Resultaten bevatten scenario- en configuratieversie. Testbesturing verandert normale spelregels niet.

### TD-005 — Monstercatalogus aansluiten

Doel: bruikbare packmonsters correct tonen en simuleren in solo en multiplayer.

Gereed wanneer: eerst een kleine selectie en daarna alle geïnventariseerde bruikbare monsters kunnen spawnen, bewegen, schade krijgen, sterven en doorlopen; HP/snelheid en animaties kloppen; netwerk- en spectatorweergave het juiste type behouden. Ontbrekende packonderdelen expliciet registreren. Speciale abilities zijn aparte vervolgkeuzes.

### TD-006 — Computerwaves met begrensde variatie

Doel: andere samenstellingen met een vergelijkbare verwachte dreiging per wave.

Voorstel: configureerbaar dreigingsbudget en regels voor aantallen, rollen, beschikbaarheid en spawnspreiding. Dreigingskosten zijn startschattingen die we met echte gevechten bijstellen.

Gereed wanneer: dezelfde seed/configuratie dezelfde wave geeft; meerdere seeds variëren; groei configureerbaar is; een afgesproken referentieverdediging op meerdere seeds wordt getest. Rapporteer spreiding in schade/doorlopers, niet alleen totale HP. Multiplayervergelijkbaarheid tussen spelers is bewust vastgelegd.

### TD-007 — Singleplayer: terugkerende monsteraankopen

Doel: geld investeren in blijvend extra gevaar met toekomstige opbrengst.

Gereed wanneer: aankoop, eerste spawn, herhaling, schaling, beloning en doorlopen volgens de vastgelegde regels werken; shop risico en opbrengst duidelijk uitlegt; gekochte monsters te onderscheiden zijn van de computerwave in resultaten. Controleer onvoldoende gold en aankopen rond fasegrenzen.

### TD-008 — Singleplayer: einde run en highscore

Gereed wanneer: de run eindigt bij verlies; alleen volledig overleefde waves volgens V02 tellen; highscore lokaal wordt bewaard en getoond; herstart schoon begint. Debugscenario's en versnelde balancetests mogen geen gewone highscores vervuilen.

### TD-009 — Multiplayer: offensieve shop en passive income

Gereed wanneer: aankopen één aanval en blijvende income geven volgens de gekozen regels; buildaankopen verspreid worden ingepland en fightaankopen direct worden verwerkt; doelbepaling bij portaalrotatie vastligt; de host gold, doel, timing en income valideert. Controleer lokale bots én host/client en voorkom dubbele uitbetaling/spawns bij fasegrenzen.

### TD-010 — Multiplayer: uitschakeling en winnaar

Gereed wanneer: spelers bij nul levens uitgeschakeld worden; hun aankopen stoppen; lopende en geplande vijanden volgens de gekozen regels worden verwerkt; laatste overlevende of gelijkspel wordt vastgesteld; alle clients dezelfde uitslag tonen. Test ook meer dan twee spelers.

### TD-011 — Eerste balancepass

Doel: een speelbare eerste balans, met bewaarde meetpunten.

Gereed wanneer: verdedigende, gebalanceerde en hebzuchtige speelstijlen op dezelfde scenario's en meerdere seeds zijn vergeleken; rendement van monsters inclusief extra verdedigingskosten wordt bekeken; resultaten en configuratie zijn opgeslagen. Multiplayer ook met verschillende tegenstrategieën bekijken. Noteer dominante strategieën, frustratie en leuke keuzes; claim geen universele balans op basis van één run of één bot.

### TD-012 — Geautomatiseerde strategieën en batchsimulaties

Voorstel: eenvoudige bots met verschillende aankoopregels spelen veel reproduceerbare runs via dezelfde gameplay-engine. Rapporteer overleving, geld, levens en spreiding; voor multiplayer ook winstpercentages per matchup en wissel startposities. Controleer versneld/headless gedrag tegen gewone runs. Bots zijn meetinstrumenten, geen bewijs van optimaal spelersgedrag.

### TD-013 — Singleplayer-upgradeshop

Nog uitwerken: aanbodgrootte, willekeur, prijzen, permanente of tijdelijke werking, stapelen, interactie met monsteraankopen en voorbeelden zoals killgold of extra projectielen. Eerst toetsen of de basiskeuze torens versus monsters al werkt.

### TD-014 — Multiplayer-upgrades onderzoeken

Nog uitwerken: welke extra keuze upgrades toevoegen naast verdediging en offensief investeren, en of dat de leesbaarheid en balans verbetert.

## Ideeënbak

- Besluit 13 november 2026: ook basisdieren toevoegen via het door de gebruiker gekozen ithappy Animals FREE-pack. Inventaris/integratie staat in TD-017; wacht op lokale import. De catalogus omvat voortaan monsters én dieren.

- Geldmonsters: lastiger dan hun gewone beloning rechtvaardigt, maar aantrekkelijk voor economie.
- Schatdragers: na bepaalde prestaties een upgradebeloning.
- Elites met een grotere risicobeloning.
- Monsters met verschillende zwaktes, zodat torenkeuze en aanvalssamenstelling ertoe doen.
- Later eventueel een lokaal visueel ticketbord bovenop dit document; voorlopig geen extra applicatie om te onderhouden.

## Werklog

### 13 november 2026 — planning opgezet

- Gespreksrichting, voorstellen en open vragen gescheiden vastgelegd.
- Bestaande multiplayerdocumentatie gebruikt als voorlopig technisch vertrekpunt.
- Eerste ticket is TD-001. Er is nog geen gameplay voor deze roadmap geïmplementeerd of getest.
