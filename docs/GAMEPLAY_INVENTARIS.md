# TD-001 — gameplay- en monsterinventaris

Datum: 13 november 2026. Scope: statische inspectie van huidige broncode en assets; geen gameplay gewijzigd, geen nieuwe Unity-playtest uitgevoerd.

> Dit is het historische vertrekpunt van TD-001. TD-015/TD-005 sluiten inmiddels solo en twee catalogustypes aan op de gedeelde kern. Zie `Assets/ValleyTD/Multiplayer/README.md` en `MONSTERCATALOGUS.md` voor het actuele gedrag; onderstaande oorspronkelijke bevindingen zijn bewaard als onderbouwing van het plan.

## Hoofdbevindingen

- Het pack bevat negen monsterpersonages en vijf losse props/effectmodellen. Een schaap zit niet in dit pack.
- De resourcepool bevat al negen keuzes, maar `testPrefab` forceert op dit moment alleen OrcAnimated.
- Alleen de apart toegevoegde OrcAnimated heeft een aantoonbaar aangesloten loopanimatie. De originele packmodellen hebben geen aangetroffen FBX AnimationStack/AnimationCurve-, Skin- of LimbNode-structuren, geen expliciete importclips en geen losse controllers/clips in het pack. Behandel ze voorlopig als statische modellen; visuele beoordeling in Unity blijft nodig.
- Multiplayer heeft een bruikbare centrale simulatie. De huidige solo-optie gebruikt een andere, oudere spawner en scenecomponenten; er is nog geen volwaardige solo-survivalmatch.
- Belangrijkste ontbrekende systemen: monsteridentiteit in de simulatie, persoonlijke incomegroei, terugkerende soloaankopen, waveafronding, uitschakeling en score.

## Codekaart

Alle paden zijn relatief aan de projectroot.

| Onderdeel | Bestand en ingang | Huidig gedrag |
| --- | --- | --- |
| Solo starten | `Assets/ValleyTD/Multiplayer/Runtime/MatchSession.cs`, Solo-knop | Vernietigt de sessie en laadt TowerDefenseMap rechtstreeks; geen eenpersoons-MatchEngine. |
| Oude solo-spawner | `Assets/HexEnemyRoute.cs`, PreviewRoute/SpawnEnemies | Blijft om de 1,5 seconde spawnen; willekeur via UnityEngine.Random; één berekende route; geen rondecyclus of levensbeheer. Scene kan serialized defaults overschrijven. |
| Oude solo-combat | `Assets/ValleyTD/Shared/Monsters/Runtime/EnemyHealth.cs`, `Assets/ValleyTD/Shared/Towers/Runtime/ArrowTower.cs`, `Assets/ValleyTD/Shared/Towers/Runtime/RunekeeperLaserTower.cs` | GameObjects, healthregistratie, kill- en goal-events. Kills geven standaard 1 gold. Geen aangetroffen consument van ReachedGoal voor solo-levens/einde. |
| Torenshop | `Assets/ValleyTD/Shared/Shop/TowerShop.cs`, BindMatch/ApplyMatchBoard/ApplyMatchState | Eigen solo-gold en offers; in matchmodus worden aankopen als commands doorgestuurd en gold/offers uit de simulatie overgenomen. |
| Matchregels en fases | `Assets/ValleyTD/Shared/Match/Core/MatchModel.cs`, MatchRules/PhaseClock | Seed 1347; 20 s Build, 3 s PortalRotation, 25 s Combat, 8 s Rest. Build alleen aan het begin; na Rest volgt opnieuw rotatie. Round wordt bij rotatiestart verhoogd. |
| Centrale gameplay | `Assets/ValleyTD/Shared/Match/Core/MatchEngine.cs`, BoardSimulation/MatchEngine | Routering, bouwen, damage, gold, automatische waves, queued summons en bots. Bevat geen MonoBehaviours maar gebruikt wel UnityEngine-math. |
| Computerwaves | `MatchEngine.Tick`, BoardSimulation.Spawn | Iedere board eigen timer; alleen orcstats. HP, snelheid en spawnfrequentie groeien met `1.15^(round-1)`. Geen compositiebudget of random monsterkeuze. |
| Aanvallen | `MatchEngine.Execute`, CommandKind.Summon | 3 gold per unit, count 1–20 per command, queue maximaal 1000. Alle aankopen gaan in queue, ook tijdens Combat; verzending met interval .75/groeifactor. Geen blijvende incomeverhoging. |
| Doelbepaling | `PortalRingPlanner` en MatchEngine.Targets | Eén gesloten ring van 2–8 spelers. Queue bewaart aantallen, geen aankoopdoel. Doel wordt bij daadwerkelijke spawn uit de huidige ring gelezen. |
| Gold en levens | `BoardSimulation.Tick`, fasecallback in MatchEngine | 30 startgold, 20 levens, +1 killgold, +5 vaste ronde-income bij rotatiestart. Doorloper kost 1 leven. Nul levens stopt het spel niet. |
| Torenstats | `MatchModel.cs`, TowerStats; `BoardSimulation.Tick` | Paladin 20/1 s, Wildfang 10/.4 s, Runekeeper 2/.25 s; bereik 4 hardcoded. Damage bij schieten; projectielvlucht visueel. |
| Bots | `MatchEngine.cs`, BotAgent.Think | Probeert torens/ophogingen, refresht uitverkochte shop, summont daarna. Seeded maar geen vergelijkbare economie-strategieën of optimale maze-AI. |
| Fixed-step uitvoering | `Assets/ValleyTD/Shared/Match/Runtime/MatchRuntime.cs`, Update | Accumulator met standaard .1 s ticks, host simuleert alle boards. Renderdt wordt op .25 s begrensd. Summary/snapshotpublicatie circa 5 Hz. |
| Scenebrug | `Assets/ValleyTD/Shared/Match/Runtime/SceneBoardDefinition.cs`, Read | Leest hexes, hoogtes, bestaande torens, water/overgangen en spawn/goal naar BoardDefinition. |
| Presentatie | `Assets/ValleyTD/Shared/Match/Runtime/BoardVisual.cs`, Apply/ApplyLive | Eén zichtbare board; hergebruikt actors uit één gemengde pool. Live-view kiest model 0; bij hergebruik wordt modeltype niet gecontroleerd. Voor meerdere types is een pool per monster-ID nodig. |
| Netwerkschema | `Assets/ValleyTD/Multiplayer/Runtime/BoardSnapshot.cs`, `MatchRuntime.Capture` | Orc-record heeft modelindex, maar Capture zet die altijd op 0. SimMinion heeft geen monster-ID. Snapshot kapt af op 256 monsters, 128 schoten; neem weergavebeperking mee bij loadtests. |
| Netwerk/lobby | `Assets/ValleyTD/Multiplayer/Runtime/MatchSession.cs`, `MatchNetworkBridge.cs` | Host-authority; protocolversie 6 en boardRevision; lokaal botspel zonder sockets. Wijziging van type-ID/schema vraagt expliciete compatibiliteitskeuze. |
| HUD/diagnostiek | `Assets/ValleyTD/Shared/Match/Runtime/MatchHud.cs`, `MatchPerformanceOverlay.cs` | Spelerkaarten, summonbediening en prestaties. Geen einduitslag of persoonlijke incomeweergave. |

## Monsterlijst en assets

Uitbreiding tijdens dit ticket: de gebruiker gaat ook [Animals FREE - Animated Low Poly 3D Models van ithappy](https://assetstore.unity.com/packages/3d/characters/animals/animals-free-animated-low-poly-3d-models-260727) toevoegen. De productpagina vermeldt animatie en URP-compatibiliteit; de lokale assetroot bevat op dit controlemoment nog geen herkenbare dierenpackfolder. Dieren zijn daarom nog geen onderdeel van de negen gecontroleerde soorten hieronder. TD-017 verzorgt inventaris en integratie na import; de catalogus moet uitbreidbaar zijn.

Basispaden: prefabs in `Assets/ThirdParty/Monster Pack/Prefabs/`, modellen in `Assets/ThirdParty/Monster Pack/Models/`. Iedere onderstaande packprefab verwijst via zijn source-GUID naar het gelijknamige FBX-model. De poolkeuzes zijn via prefab-meta-GUIDs gecontroleerd tegen `Assets/ValleyTD/Shared/Resources/HexMonsters.asset`.

| Monster | Packprefab + FBX-basenaam | In resourcepool | Animatie / aandachtspunt |
| --- | --- | --- | --- |
| Alien grunt | Alien_Grunt | Ja, index 0 | Statisch packmodel; eigen loopanimatie ontbreekt. |
| Alien leader | Alien_Leader | Ja, index 1 | Apart model; zelfde animatiebeperking. |
| Alien undercover | Alien_Undercover | Ja, index 2 | Apart model; zelfde animatiebeperking. |
| Minotaur | Minotaur | Ja, index 3 | Statisch packmodel; eigen loopanimatie ontbreekt. |
| Orc | Orc | Origineel nee; OrcAnimated op index 4 | `Assets/ValleyTD/Shared/Monsters/OrcAnimated.prefab` vervangt de statische packorc in de pool. |
| Skeleton | Skeleton | Ja, index 5 | Apart model; eigen loopanimatie ontbreekt. |
| Skeleton mage | Skell_Mage | Ja, index 6 | Apart model/uitrusting; nog geen magische gameplay-ability. |
| Skeleton warrior | Skell_Warrior | Ja, index 7 | Apart model/uitrusting; nog geen afzonderlijke combatstats. |
| Werewolf | WereWolf | Ja, index 8 | Statisch packmodel; eigen loopanimatie ontbreekt. |

De drie aliens en drie skeletons zijn afzonderlijke packpersonages/varianten, niet automatisch aparte gameplayrollen. Orc en OrcAnimated zijn dezelfde monsteridentiteit met twee visuele uitvoeringen, geen tiende monster.

Geen monsters: `Axe`, `Sword`, `Raygun` (uitrusting), `Fireball`, `Dirt` (effect/prop). Elk heeft een prefab en FBX; niet opnemen als shopminion. Geen overige prefabvarianten of losse `.anim`/`.controller`-bestanden aangetroffen in het pack.

### Bestaande geanimeerde orc

- `Assets/ValleyTD/Shared/Monsters/OrcWalk.fbx`: FBX bevat animatie-, skin- en bonegegevens.
- `Assets/ValleyTD/Shared/Monsters/OrcWalk.fbx.meta`: expliciete clip **Orc Walk**, frames 0–30, loopTime 1.
- `Assets/ValleyTD/Shared/Monsters/OrcWalk.controller`: standaardstaat Orc Walk, gekoppeld aan die clip.
- `Assets/ValleyTD/Shared/Monsters/OrcAnimated.prefab`: controller override op het OrcWalk-model.
- `Assets/ValleyTD/Shared/Resources/HexMonsters.asset`: `testPrefab` verwijst naar OrcAnimated; `HexMonsterPool.GetSpawnChoices` retourneert daardoor een array met uitsluitend dit prefab.
- `HexEnemyRoute.PrepareMonster` kan modellen qua hoogte/materialen normaliseren. De oude solo-route gebruikt bob-beweging wanneer een controller ontbreekt. BoardVisual heeft die bobfallback niet; alleen het model laten verplaatsen kan wel, maar animatiepariteit is een expliciete contentkeuze.

## Verschillen met README en gewenste richting

De gameplaypassages van `Assets/ValleyTD/Multiplayer/README.md` komen in hoofdlijnen overeen met de gelezen code: doorlopend combat buiten fases, orcgroei, vaste kosten en doorspelen op nul levens zijn daadwerkelijk aanwezig. De README zegt terecht dat income bij een ronde hoort, maar specificeert de callbacktijd niet: de code betaalt bij PortalRotation, niet Combat.

| Gewenst | Nu aanwezig | Benodigde keuze/aanpassing |
| --- | --- | --- |
| Herhaalde build → fight | Alleen eerste Build, daarna Rest → Rotation → Combat | V01; Rest hernoemen/hergebruiken of fasecyclus aanpassen. |
| Gevarieerde vergelijkbaar zware waves | Alleen steeds snellere/sterkere orcs | Catalogus, waveplan en gekalibreerd dreigingsbudget. |
| Summon tijdens fight direct | Altijd queue en interval | Aparte buildplanning en directe combat-commandafhandeling. |
| Blijvende income per multiplayeraankoop | Alleen vaste roundIncome | Persoonlijke income en expliciete uitbetalingsvolgorde. |
| Solo zelf gekochte monsters elke wave | Geen solomonstershop of matchrondes | Gedeelde eenpersoonskernel plus blijvende aankooplijst. |
| Solo overleving/highscore | Alleen eindeloos spawnen; geen eindconditie | Waveafronding, levens/einde en scoreopslag. |
| Laatste speler wint | Iedereen blijft doorspelen | Uitschakelregels, doelring aanpassen en winnaar/gelijkspel. |

## Hergebruik en technische volgorde

Aanbeveling: gebruik BoardSimulation/MatchEngine als enige toekomstige gameplaykern voor solo, multiplayer en tests. Breid de bestaande kern uit in plaats van nieuwe wave/economieregels in HexEnemyRoute te bouwen.

1. TD-002 legt een klein regelcontract en een referentiescenario voor de eerste versie voor. Ontwerpkeuzes blijven herkenbaar als voorstel totdat de gebruiker ze accepteert.
2. TD-003 maakt een enginevriendelijke catalogus met stabiele monster-ID's. Gebruik ID's voor gameplay; arrayvolgorde is geen netwerkcontract. Unity mag via een ScriptableObject assets aan die ID's koppelen; een export/rekentabel is afgeleid, niet een tweede bron.
3. Nieuw TD-015 maakt één board mogelijk in de kernel en een dunne solo-entry zonder netwerk; bij één board geen PortalRingPlanner.Next aanroepen. Portaalrotatie van echte multiplayer behouden. Oude scenecomponenten moeten worden uitgeschakeld zodat er geen dubbele spawner/damage draait.
4. TD-004 kan vervolgens solo- én multiplayerscenario's via dezelfde fixed-step kern draaien, los van presentatie. Geen volledige multiplayerlobby nodig voor iedere test.
5. TD-005 bewijst eerst twee verschillende types (OrcAnimated + één statisch packmonster), inclusief hergebruik van actors en host/client; TD-016 breidt die aansluiting uit naar de overige zeven.
6. TD-006 maakt en toetst waveplannen op deze basis. Een kern met alleen UnityEngine-math kan snel in Unity EditMode getest worden; een losse .NET-CLI is geen gratis bestaande mogelijkheid en niet nodig voor de eerste versie.

Tickgrootte moet vast blijven in balancetests. MatchEngine.Tick verwerkt eerst Clock.Advance, daarna bots/spawns en combat voor de hele dt. Een hele fase in één grote tick overslaan is daarom niet equivalent aan veel kleine ticks. Versnellen betekent méér vaste ticks draaien, niet grotere dt gebruiken.

Randomness: portaalplanner, boardshop en bots hebben eigen seeded System.Random-instanties. Nieuwe waverandomness apart seeden zodat een shoprefresh niet onverwacht de toekomstige computerwave verandert. Bestaande seeds garanderen geen identieke resultaten tussen willekeurige toekomstige runtime-/algoritmeversies; log ook configuratie en scenarioversie.

## Bestaande verificatie en gaten

`Assets/ValleyTD/Shared/Match/Tests/Editor/MatchCoreTests.cs` bevat 14 testmethoden met in totaal 20 cases (één methode met 7 playercountvarianten). Assembly: `Assets/ValleyTD/Shared/Match/Tests/Editor/ValleyTD.Match.Tests.asmdef`, verwijst naar Core en draait in Unity Editor/Test Runner → EditMode.

Aanwezige dekking: gesloten/reproduceerbare portaalringen; spawngaten zonder bewegingsstop; doorspelen bij nul levens; routebescherming; summon-doelen; deterministische bots; aankopen tijdens combat; drie torentypes en laserlocks; rondegroei; hergebruikte minionstats; ongeldige commands zonder goldverlies.

Er staan historische XML/logresultaten onder `artifacts/`, bijvoorbeeld `OrcRoundGrowthTests.xml` (19 geslaagde cases op 12 november 2026). Dit is geen nieuwe run en geen bewijs dat iedere huidige case nu slaagt. Geen Unitytests opnieuw uitgevoerd voor dit documentatieticket.

Ontbrekende verificatie voor vervolgtickets: meerdere monstertypes in snapshots/actorpools, incomegrensgevallen, terugkerende soloaankopen, echte eliminatie, highscore, spreiding over seeds en parity tussen normale en versnelde runs. Bestaande test die doorspelen op nul eist moet bij het eliminatieticket bewust worden aangepast.

Assetcontrole voor TD-001: prefab-/modelbestaan, GUID-koppelingen, poollidmaatschap, override en animatiebestanden statisch gecontroleerd. Geen nieuwe rigs, animaties of abilities gemaakt. Loopkwaliteit, schaal, materiaal en silhouet van alle negen moeten in de contenttickets visueel worden beoordeeld.

## Git en Unity

Huidige instellingen zijn al geschikt: `ProjectSettings/VersionControlSettings.asset` bevat **Visible Meta Files** en `ProjectSettings/EditorSettings.asset` heeft serializationmode **2 / Force Text**. Een root-.gitignore ontbrak bij de eerste controle en is toegevoegd met caches/builds/gegenereerde IDE-bestanden uitgesloten. Assets én hun `.meta`-bestanden, Packages, ProjectSettings, tickets en tools blijven versieerbaar. Geen git init/add/commit namens de gebruiker uitgevoerd.
