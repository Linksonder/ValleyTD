# Balance Lab en computerwaves

> Historical reference. The Balance Lab editor window and its standalone batch check have been retired. Production wave settings and automated wave tests are maintained under `Assets/ValleyTD/Shared`.

## Snel proberen

Open **Tools → Tower Defense → Balance Lab** in Unity. Play Mode is niet nodig.

1. Kies seed, startwave, aantal fights, startgold en levens. De standaardverdediging is een opgeslagen 8×6-testbord met één Paladin op (3,2).
2. Kies eventueel meerdere opeenvolgende seeds. “Ticks per editorupdate” verandert alleen de uitvoersnelheid; de vaste simulatietick blijft in het scenario staan.
3. Klik **Start met huidige catalogus + wave-instellingen**.
4. Bekijk gold, kills, doorlopers en levens per ronde, plus min/gem/max levensverlies over de batch. JSON- en CSV-bestanden staan in de getoonde map onder `artifacts/Balance`.

Wil je je eigen verdediging testen: stop Play Mode, open `TowerDefenseMap`, plaats de gewenste torens/hoogtes en klik **Neem huidige scenebord + verdediging over**. Dit kopieert het volledige bord naar het scenario; het wijzigt de scene niet. Bewaar het scenario als JSON om later exact hetzelfde bord te gebruiken. Alle testspelers krijgen diezelfde verdediging; er zijn geen bots in deze eerste versie.

De Gameview-test blijft gewoon Solo of multiplayer via het menu. Dezelfde wavegenerator, routering, combat en economy draaien daar en in het lab. Er wordt geen highscore opgeslagen door het lab.

## Reproduceerbaarheid

`Tools/Balance/scenarios/basis-01.json` is nu een uitvoerbaar scenario (versie 2); de oude brainstormspecificatie is vervangen. Het bevat map/towers, MatchRules, startwave, stopvoorwaarden en optionele geplande commands.

- Een latere startwave is een **verse startsnapshot** met die moeilijkheid, geen replay van alle eerdere aankopen of damage. Je krijgt geen overleefde fights voor rondes die niet gesimuleerd zijn.
- De teller in het resultaat is een voorlopige debugmetric: overleefde afgeronde fightfases in deze run. De normale game-over/highscoretickets blijven apart.
- Resultaten bevatten het volledige gebruikte scenario, gesorteerde catalogusdata, configuratiehash, hash van de Core-broncode en engineversie. Oude monsterwaarden kun je via Git terughalen; JSON-resultaten maken de gebruikte waarden ook inspecteerbaar.
- Het lab gebruikt bij starten **de huidige catalogus en WaveSettings-asset**. Een geladen scenario met oudere instellingen wordt daarmee bewust bijgewerkt. Vergelijk hashes om vast te stellen of twee runs werkelijk dezelfde invoer hadden. De onderliggende BalanceSimulation kan ook rechtstreeks het opgeslagen regelprofiel uitvoeren.
- “Stop bij nul levens”, aantal fights en maximaal aantal ticks zijn teststopvoorwaarden; ze voegen geen nieuwe gameplayregels toe aan de matchkern.

## Resultaten lezen

CSV bevat één regel per klokronde en board: begin/eindgold, ronde-income, killgold, uitgaven, kills, doorlopers en werkelijk verloren levens. De initiële Build kan een regel met ronde `startWave-1` hebben als daar aankopen plaatsvinden.

JSON bevat daarnaast alle succesvolle transacties/combat-events, geaccepteerde/geweigerde scenariocommands, waveplannen met spawnmomenten/kosten en een uitsplitsing per type, herkomst, aanvaller en **spawnronde**. Een monster uit wave 1 dat in ronde 2 doorloopt staat dus als event in klokronde 2 met spawnRound 1. Goldregels sluiten aan als `eind = begin + income + killgold - uitgaven`.

Fights worden niet uitgevochten voor het stoppen van een test. JSON vermeldt ook resterende monsters; de laatste wave hoeft dus nog niet volledig afgehandeld te zijn. Vergelijk daarom dezelfde stopvoorwaarden en hetzelfde tijdvenster.

Geplande commands staan in `actions`, bijvoorbeeld:

```json
{"tick": 0, "player": 0, "kind": 1, "offerKind": 0, "x": 0, "y": 0, "count": 1}
```

Dit refresht de shop op tick 0 (`kind`: Buy=0, Refresh=1, Summon=2). Bij Buy kiest `offerKind` het type uit de huidige shop: Paladin=0, RaiseHex=1, Wildfang=2, Runekeeper=3. Een geweigerde aankoop wordt als geweigerd geregistreerd en kost geen gold. Gebruik de gewone matchkosten; de test creëert geen gratis torens buiten de expliciet voorgeladen verdediging.

## Wave-instellingen in Unity/Git

- `Assets/ValleyTD/Shared/Resources/Monsters/WaveSettings.asset`: aan/uit, basisbudget, budgetgroei, maximum units, spawnjitter, begrensde variatie in samenstelling en maximaal opeenvolgende gelijke types (zolang een alternatief past).
- `Orc.asset` en `Skeleton.asset`, onder **Wave**: meedoen, basisdreigingskosten, eerste beschikbare wave en relatief gewicht.
- De gewone stats/HP-/snelheidsgroei blijven op de monsterassets staan. Iedere spawn krijgt een snapshot van die waarden; oudere monsters veranderen niet als een nieuwe wave begint.

Voor de twee types starten de kosten op Orc=10 en Skeleton=8. Iedere latere wave prijst de **daadwerkelijk gegroeide** HP/snelheid mee. Het totale budget groeit standaard 35%; de oude automatische spawnfrequentiegroei wordt niet nog eens op budgetwaves toegepast. Betaalde orcs gebruiken voorlopig nog het bestaande summoninterval/de bestaande economie.

Met twee gelijk gewogen types begrenst compositionVariation=.05 elk type tot ongeveer 55% van het budget, met afronding op hele monsters. Volgorde en timing variëren nog steeds. Kleine budgetten kunnen alleen ruimte bieden voor één duur monster; controleer het werkelijke budgetgebruik in het plan. Een geraakte unitcap wordt expliciet gemeld als `capped` en is geen geslaagde balansmeting. Ongeldige/onbetaalbare of numeriek te grote budgetconfiguraties worden afgewezen.

Alle multiplayerboards krijgen per ronde hetzelfde computerplan. Wave-randomness gebruikt seed + rondenummer en is onafhankelijk van shops, bots en portaalrotaties. De netwerkhandshake vergelijkt ook de wave-instellingen; gebruik gelijke actuele builds/configuraties op alle peers.

Normale nieuwe solo-/bot-/hostmatches kiezen standaard een verse seed. Zet **Randomize Seed** op Match Session uit om Rules.seed opnieuw te gebruiken. De consolelog MATCH_STARTED/MATCH_RUNTIME_READY vermeldt de gekozen host/soloseed. De commandline-testmodus `--td-test` houdt de ingestelde seed vast; Balance Lab gebruikt altijd de seed die je daar kiest.

## Eerste referentiemeting

De vaste seeds, verdediging en vooraf gekozen meetgrenzen staan in `Tools/Balance/ACCEPTATIE.md`. Die meting toetst daadwerkelijk levensverlies in de gevechtskern, niet alleen totale HP of budget. Het resultaat geldt voor die verdediging en dat tijdvenster; andere torens, kaarten en toekomstige monsterabilities vragen eigen referenties.

Testhelpers: `Tools/Validation/BalanceChecks.cs` voor de seedreeks en de Unity EditMode-tests `WaveBalanceTests`. Helpers worden alleen naar de geïsoleerde validatiekopie gekopieerd; de normale game heeft ze niet nodig.
