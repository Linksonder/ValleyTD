# Valley TD — actuele richting en tweeweekse campagne

Bijgewerkt: 16 november 2026. Campagne: 16–29 november 2026.

Dit actuele blok vervangt conflicterende richting hieronder. Storybestanden in Tools/mini-jira/tickets zijn leidend voor status en uitvoering. Nu uitsluitend documentatie gewijzigd; implementatie volgt op een volgende opdracht.

## Testafspraak — 16 november 2026

Het project wordt bewust kleiner en verandert de komende tijd sterk. Test per wijziging alleen relevante actuele spelregels en een kleine passende smoke-check. Oude roster-, evolutie-, shard- en balansverwachtingen zijn geen verplichte regressiepoort voor de base-only slice. Pas achterhaalde verwachtingen aan of archiveer ze bij het betreffende werk; geen standaard volledige testsuite of uitgebreide balansruns. Een brede run alleen bij concrete aanleiding. Bestaande assets/IDs niet zonder afzonderlijke scope grootschalig verwijderen.

## Art-workflow

Geen herhaalde vragen om Unity naar voren te halen of te refreshen (gebruikersvoorkeur 16 november 2026). Werk zelfstandig en laat editor-import/buildverzoeken wachten tot Unity kan verwerken. Vraag alleen bij een echte blokkade die zelfstandige voortgang verhindert. Python-generators documenteren en indelen in benoemde methoden; alleen daadwerkelijk benodigde gedeelde onderdelen extraheren. Hergebruik betekent steenprimitieven met vaste maten, metselwerkfuncties en decoraties; geen volledige torens uitrekken. Nieuwe vormen eerst in Blender beoordelen. Unity-FBX pas na vormreview expliciet exporteren.

## Art-workspace — TD-048

De vier basistorens krijgen eigen mappen onder Assets/ValleyTD/Shared/Towers/<Trait>/<Tower>, met Source~/generate.py en .blend, Models, canonical prefab, TowerDefinition en README. Herbruikbare Python-onderdelen blijven per trait in Shared/Source~. Zie Assets/ValleyTD/Shared/Towers/README.md. TowerExpose_Organized is de aparte kijk-scene; de oorspronkelijke TowerExpose blijft bewaard. De nieuwe tower tester valt buiten deze opdracht.

## Eerst opschonen — TD-047

Nieuw gebruikersbesluit: vóór de campagne eerst vier basistorens (Justicar Watchtower, Wildfang Lookout, Runekeeper, Sporeborn), vier traits en losse hexes. Upgrades tijdelijk uit de speelbare flow. Nieuwe shardprogressie en polyhexen blijven vervolgwerk.

## Grof projectplan

- **Week 1:** spelcontract besluiten; kleine multiplayer-slice met gemengde RNG-shop, permanente polyhex-maze en losse trait-shards/affinity, op basis van bestaande traits.
- **Week 2:** towers verplaatsen met behoud van levels, compacte laptop-UI aansluiten en minion-counters/economie uitwerken.
- **Parallel:** geïsoleerde Crowd Movement Playground met drie algoritmes; daarna evaluatie vóór eventuele latere integratie.
- **Afronding:** multiplayerplaytest van go wide versus go tall; bevindingen en vervolgprioriteiten bewaren. Prioriteitenplan, geen garantie dat alles binnen twee weken af is.

## Nieuwe designbasis

Multiplayer Tower Defense × TFT × Legion TD. Build the maze. Adapt the army. Invest in your traits.

Conceptuele loop Buy → Build → Fight; koppeling met bestaande klokfases en doorlopende combat wordt besloten in TD-038. Eén gemengde gerandomiseerde shop biedt basic towers, aparte special towers, polyhex-hextiles en trait-shards. Gold betaalt aankopen en rerolls; geen onbeperkte RNG-vrije towerkoop.

Hextiles verhogen terrein, zijn niet roteerbaar en na bevestiging permanent; preview verplicht en minionroute blijft geldig. Torens mogen tijdens Build verplaatsen met behoud van upgrades. Trait-shards levelen torens met stijgende kosten; affinity ontgrendelt specials in de shop-pool en verdwijnt niet bij sharduitgave. Basic towers evolueren niet naar specials; uitgebreide individuele upgradebomen vervallen.

Veel goedkope towers en een lange maze moeten even interessant zijn als enkele zeer sterke towers op minder terrein. Hogere levels beogen betere shard-efficiëntie; dekking en counters geven wide voordelen. Minions sturen draagt bij aan economie. Countervoorbeelden zijn swarm, splitter, armored, sprinter, shielded en stealth; concrete slice volgt in TD-044.

Compacte Engelse laptop-UI behouden: links traits/affinity/shards, midden grid, onder shop, rechts leaderboard met aanval/verdediging, boven wave/fase/timer.

Circa 10 traits × 7 torens is langetermijnrichting, geen tweeweekse contentbelofte. Grid circa 10 × 16 en circa 100 towers zijn te toetsen richtwaarden.

## Open besluiten

TD-038: affinitybron/drempels, levels/kosten/effecten, shardbundels, shopslots/hextilegarantie, gedeelde spelersvoorraad, fase/incomecontract, gratis opening/directe gold-upgrades, opslag/verkoop en round rewards (1 uit 3). De losse Justicars / Affinity 3 / Guard / Priest / Cathedral-notitie is een voorbeeld, geen vastgesteld roster of drempel.

## Tickets en opschoning

TD-038 en TD-045 zijn onafhankelijk ready. TD-039 t/m TD-044 en TD-046 zijn backlog met afhankelijkheden. TD-011 sluit af met multiplayerbalans. Ready betekent beschikbaar voor een volgende opdracht, geen gestart werk.

TD-013/TD-014 zijn rejected wegens vervanging door nieuwe progressie. TD-050 (bestand TD_050.md had nog geen metadata) is rejected ten gunste van playground/evaluatie. Done-tickets blijven historie, inclusief oude evolutie, gold-upgrades en gratis hexen; geen actuele designvereisten. TD-007/TD-008/TD-012 blijven backlog buiten de campagne.

**Bordbeperking:** mini-jira ondersteunt nu alleen backlog/ready/doing/done. De gevraagde rejected-status staat in de MD’s, maar geeft op het huidige bord een metadatafout. Toolcode is niet aangepast.

---

## Historisch plan — tot en met 14 november 2026

Bewaartekst voor context. Conflicterende richting, oude statustabellen en open vragen zijn vervangen door het actuele blok en storybestanden hierboven.

# Valley TD — plan en tickets

Bijgewerkt: 14 november 2026.

> Het live ticketbord staat nu in `Tools/mini-jira`. Start met `npm start` vanuit die map. De Markdown-stories in `Tools/mini-jira/tickets` zijn vanaf nu leidend voor ticketstatus en uitvoering; het ticketoverzicht hieronder is het oorspronkelijke plan. Dit document blijft de bron voor spelrichting en open ontwerpvragen. Zie `Tools/mini-jira/README.md` voor gebruik.

> TD-002: concrete antwoorden als **voorstel** uitgewerkt in `SPELREGELS_VOORSTEL.md`, met testspecificatie `Tools/Balance/scenarios/basis-01.json`. V01–V10 hieronder blijven open waar het voorstel nog niet is aanvaard. De JSON is nog geen uitvoerbare testmodus. TD-003 is beperkt tot onafhankelijk cataloguswerk; andere afhankelijke gameplaytickets blijven backlog tot hun regels zijn vastgesteld.

## Samenwerking

- Taalafspraak gebruiker (13 november 2026): alle nieuwe en bijgewerkte game-interface, knoppen en ondersteunende tools zijn Engels. Bestaande interface geleidelijk vertalen wanneer die wordt aangepast; geen verplichte volledige vertaalronde. Het gesprek met de gebruiker blijft Nederlands.
- TD-004/TD-006 zijn inmiddels afgerond: `Tools/Balance/scenarios/basis-01.json` is nu een uitvoerbaar JSON-scenario (versie 2), geen losse brainstormspecificatie meer. Zie `BALANCE_LAB.md` en `Tools/Balance/references` voor bediening en referentieresultaten. Eerdere statusbeschrijvingen hierboven zijn historisch.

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
- Singleplayer: zoveel mogelijk waves overleven; iedere afgeronde fightfase die je overleeft telt voor de highscore, ook als er nog monsters lopen (bevestigd 13 november 2026).
- Niet wachten op uitvechten: de rondeklok loopt door, monsters en torens blijven actief tussen fases en oude waves kunnen met nieuwe overlappen (bevestigd 13 november 2026).
- Multiplayer: als laatste speler overblijven. Monsters sturen helpt zwaktes van tegenstanders uit te buiten.
- Beide modi hebben een monstershop. Singleplayer koopt extra tegenstand voor zichzelf; multiplayer koopt aanvallen op andere spelers.
- Singleplayer: iedere aankoop roept het gekochte monster één keer op voor die ronde; geen herhaling in latere waves. Monsters kopen kan uitsluitend tijdens Fight, via Offense; Build/Rest is alleen voor verdediging (bevestigd 14 november 2026).
- Multiplayer: een aankoop stuurt volgens het oorspronkelijke idee één monster en verhoogt blijvend het passive income.
- Passive income wordt bij de start van de fight uitgekeerd. De precieze afhandeling rond fasegrenzen moet expliciet worden vastgelegd.
- Multiplayer: uitsluitend tijdens Fight monsters kopen via Offense op het bord van het huidige doel; aankopen spawnen vrijwel direct. Defense toont het eigen bord en de torenshop. Geen monsteraankopen tijdens Build/Rest of PortalRotation.
- Singleplayer mag als richting veel of al het geld in monsters investeren. De benodigde verdediging moet het risico vormen; een aankooplimiet is nog geen vastgestelde regel.
- Prijzen en opbrengsten uit de brainstorm zijn voorbeelden, geen definitieve balanswaarden.

### Voorstellen die nog geen vast besluit zijn

- Singleplayerbeloning alleen bij het doden van het gekochte monster.
- Een upgradeshop met een klein willekeurig aanbod tijdens build, met permanente upgrades voor die run.
- Economie-upgrades, directe torenkracht en specialisaties als verschillende upgradecategorieën.
- Upgrades ook in multiplayer: voorlopig later onderzoeken.
- Nieuwe monsters eerst met eenvoudige rollen invoeren; bijzondere abilities pas toevoegen als ze een nuttige keuze opleveren.

## Aansluiting op de bestaande game

Bron: `Assets/ValleyTD/Multiplayer/README.md`, gelezen op 13 november 2026. Dit is documentatie, nog geen verificatie van de actuele implementatie.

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
| V01 | Bevestigd: niet wachten op uitvechten; vijanden/torens blijven actief, rondes lopen op de klok door. Exacte faseduren/naamgeving nog voorstel. | Fasen en waveafronding |
| V02 | Bevestigd: iedere afgeronde fightfase die je overleeft telt voor de highscore, ook met resterende vijanden. Exacte fatale grenstick nog specificeren. | Highscore |
| V03 | Geeft singleplayer extra killgold, passive income, upgrades, of een combinatie? Wat gebeurt bij doorlopen? | Singleplayereconomie |
| V04 | Bevestigd: alleen Fight-aankopen via Offense, met vrijwel directe spawn. Geen monsteraankopen tijdens Build/Rest. Elke aankoop spawnt eenmalig, zonder herhaling. | Singleplayershop |
| V05 | Vervallen: geen terugkerende aankooplijst; verkoop en herhalingsschaling zijn geen vereisten. | Blijvend risico en rendement |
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
| TD-007 | Singleplayer: eenmalige monstersummons | Uitwerken | TD-002, TD-005, TD-006 |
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

### TD-007 — Singleplayer: eenmalige monstersummons

Doel: gekochte monsters eenmalig oproepen op het eigen bord, zonder herhaling in volgende waves.

Actuele scope en voortgang staan in het leidende ticket `Tools/mini-jira/tickets/singleplayer/TD-007.md`. Het eerdere terugkerende investeringsmodel is vervallen (14 november 2026).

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

### 13 november 2026 — TD-004 en TD-006

- Balance Lab met scenario-opslag, vaste ticks, beginwave/defensie en JSON/CSV-resultaten toegevoegd.
- Computerwaves gebruiken nu seeded budgetplannen met begrensde samenstellings-/timingvariatie; alle multiplayerboards delen het basisplan.
- Defaults en meetafspraak staan in `Tools/Balance/ACCEPTATIE.md`; twee seedreeksen slagen binnen dezelfde vooraf gekozen levensverliesband. Resultaten zijn alleen een referentie voor de gekozen verdediging.
- Gebruik: `BALANCE_LAB.md`. De storybestanden blijven leidend voor actuele status.

### 13 november 2026 — planning opgezet

- Gespreksrichting, voorstellen en open vragen gescheiden vastgelegd.
- Bestaande multiplayerdocumentatie gebruikt als voorlopig technisch vertrekpunt.
- Eerste ticket is TD-001. Er is nog geen gameplay voor deze roadmap geïmplementeerd of getest.

### 13 november 2026 — TD-016 en TD-017

- Volledige catalogus met negen monsters en zeven geïmporteerde dieren, lokale schone prefabs en Engelse previewbrowser.
- Dieren gebruiken hun echte loopclips; afzonderlijke schaal, stats en waveprofielen zijn configureerbaar.
- 48 Unity-tests, runtimecontroles en Windows-build geslaagd. Zie `CREATURE_CATALOG.md`.

### 13 november 2026 — TD-018

Authored escalation from 12 to 500 creatures across 20 waves, with a 20-second spawn window. Seeded order/timing variation, then 12% count growth and rotating composition proportions. Additional stat growth initially disabled. No test runs requested; see WAVE_PROGRESSION.md for configuration and prototype limits.

### 13 november 2026 — TD-019 / TD-020

- Cannon and piercing Ballista with rotating weapons, shared combat and six-card shop. See SIEGE_TOWERS.md.
- Tilt shift off, native-resolution preview, PC 4x MSAA and smooth mouse-wheel zoom with Home reset. See CAMERA_CLARITY.md.

### 13 november 2026 — TD-022

Shared horde movement added with small configurable ground circles, route spreading, local separation and spawn admission queues. Mixed500 checked through narrow bends and on the actual map. See HORDE_MOVEMENT.md.

### 13 november 2026 — TD-023

Crowd footprint defaults reduced to 0.07 / 0.10 / 0.13 with proportional entrance spacing. Facing follows filtered tick movement with a turn-rate limit, avoiding spins from local steering corrections. 63 EditMode tests passed. See HORDE_MOVEMENT.md.

### 13 november 2026 — TD-024

Replaced per-creature route branching with a cached shared hex sequence, recalculated on terrain edits. Only sustained congestion permits a less crowded downstream alternative. Progression waves release compact packs of up to12 creatures; leaders pace themselves to keep their pack together.66 tests passed; actual opening-wave render shows12 chickens within1.25 world units after6 seconds. See HORDE_MOVEMENT.md.

### 13 november 2026 — TD-025

Front-to-back movement, flexible pair side offsets, local pack alignment and gentle lateral cohesion. Deliberate leader pacing now starts at4 active members. Suite68/68 plus dedicated bend pair passed (42.65s solo /42.75s pair). See HORDE_MOVEMENT.md.

### 13 november 2026 — TD-026

First playable Justicar progression: Watchtower, Sun Arbalest and Votive Chapel, with duplicate-card shards, levels, affinity unlocks, clean source-level requirements and evolution resetting to Level 1 / empty shards. Editable definitions, placeholder models, floating labels and an in-game tree. Solo/local multiplayer smoke, progression tests and Windows build passed; see JUSTICAR_PROGRESSION.md for validation scope and how to play.

### 13 november 2026 — TD-027 / TD-028 / TD-029

Replaced dense shop text with nine portrait cards showing name and Tier. Shared hover details explain prices, effects, tower levels and evolution requirements. Justicar shard diamonds fill in trait colour. A left-side trait rail appears from two towers and opens a visual Tier tree with connecting lines, greyscale locked portraits and relationship padlocks. Direct model clicks now target the correct tower for feeding/evolution. Solo/local multiplayer runtime checks, native editor visual checks and Windows player build validation recorded in artifacts/TowerUXClickRuntime.log and artifacts/TowerUXClickBuild.log. Portrait sources and generation prompts: Tools/Art/TowerIconPrompts.md.

## Playtestroster — 14 november 2026

Uitgevoerd op verzoek: drie traits (Justicars/Paladins, Wildfang, Runekeepers),
ieder zeven vormen in verdeling 2/3/2 op tier 1/2/3; unlocks bij eigen trait-affinity
10 en 30. Hogere vormen direct bouwen, shardlevels blijven een apart systeem.
Justicars terug naar Paladin-art met blauw/goud. Blauwe geldige bouwhexen en paarse
upgradehexen bij selectie. Multiplayer blijft prioriteit. Zie TD-030/TD-031 en
TOWER_ROSTER_PLAYTEST.md voor de exacte vormen, prijzen en eerste balansmeting.

## Justicar-torens in Unity — TD-053

De drie goedgekeurde Blender-modellen zijn nu Unity-prefabs: Watchtower, SunspireBeacon en SanctuaryOfGrace, elk in de eigen Assets/ValleyTD/Shared/Towers/Justicars-submap. Ze staan naast elkaar in TowerExpose_Organized met een groepscamera; Tower Viewer kan ze individueel kadreren. Sunspire en Sanctuary blijven visuele prototypes zonder extra shopaanbod of nieuwe combatregels. Gerichte asset-/scenecontrole en preview geslaagd; geen volledige oude gameplaytestsuite.
