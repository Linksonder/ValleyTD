# Monstercatalogus — TD-003

**Actuele spelersgids:** zie [CREATURE_CATALOG.md](CREATURE_CATALOG.md) voor alle 16 soorten, multiplayerprijzen, inkomen en de vier tanks/runners zonder inkomensbonus. Aankopen zijn eenmalige summons; onderstaande technische notities zijn deels historisch.

## Opslag en Git

We gebruiken Unity ScriptableObjects, opgeslagen als tekst/YAML `.asset`-bestanden. Dit past bij de bestaande Force Text-instelling en is rechtstreeks in de Unity Inspector te bewerken. Geen losse JSON-parser, database of tweede balansbestand.

- Catalogus: `Assets/ValleyTD/Shared/Resources/Monsters/MonsterCatalog.asset`.
- Eerste monster: `Assets/ValleyTD/Shared/Resources/Monsters/Orc.asset`.
- Elk monster krijgt zijn eigen asset: kleinere Git-diffs en minder kans op conflicten.
- Commit de assets **samen met hun `.meta`-bestanden**, de scripts en hun `.meta`-bestanden. Git bewaart de historie; geen handmatig versieveld per wijziging nodig.
- `id` is de blijvende identiteit, bijvoorbeeld `orc` of later `sheep`. Bestandsnaam, weergavenaam en de volgorde in de catalogus mogen veranderen. Een ID wijzigen nadat saves/netwerk ernaar verwijzen vereist een bewuste migratie.

Unity beschrijft deze data-aanpak en tekstserialisatie ook in [Separate game data and logic with ScriptableObjects](https://unity.com/how-to/separate-game-data-logic-scriptable-objects).

## Bewerken en toevoegen

1. Selecteer `Orc.asset` in het Project-venster om stats en prefabkoppeling te bekijken.
2. Nieuw monster: **Assets → Create → Tower Defense → Monster Definition**. Geef meteen een unieke ID, weergavenaam, stats en prefab op. Een gekopieerd asset houdt eerst dezelfde ID: pas die bij een nieuwe soort aan.
3. Voeg het definitie-asset toe aan de lijst in `MonsterCatalog.asset`. Nieuwe visuele uitvoering van dezelfde soort: verander de prefabkoppeling, maak geen tweede soort met dezelfde ID.
4. Inspectors tonen fouten voor ontbrekende prefabs, ongeldige waarden en dubbele IDs. Gebruik ook **Tools → Tower Defense → Validate Monster Catalogs** om alle catalogi te controleren.

IDs gebruiken kleine letters, cijfers, underscores of koppeltekens en beginnen met een letter. Stats bevatten basis-HP, snelheid, gewone killgold, lekschade en afzonderlijke HP-/snelheidsgroei. Spawnfrequentie en wavesamenstelling horen bij het latere waveplan, niet bij de prefab.

Solo- en multiplayeraanbod zijn aparte optionele configuraties: prijs en totale solo-killbeloning, of prijs en multiplayer-incomeverhoging. `enabled` staat op beide orcaanbiedingen uit: de toekomstige shopbalans is nog niet vastgesteld. Uitgeschakeld aanbod mag prijs nul hebben; ingeschakeld aanbod moet een positieve prijs hebben. Nulbeloningen/lekschade zijn geldig, negatieve en niet-eindige waarden niet. Validatie meldt fouten en herschrijft geen cijfers stilzwijgend.

## Wat deze stap oplevert

- `Assets/ValleyTD/Shared/Match/Core/MonsterCatalog.cs`: enginevriendelijke datatypes en gevalideerde catalogussnapshot zonder prefab-/scenereferenties.
- `Assets/ValleyTD/Shared/Monsters/Catalog/`: Unity-assetlaag met prefabkoppelingen en Create-menu's; aparte assembly verwijst naar Core.
- `MonsterCatalogAsset.CreateRuntimeCatalog()` valideert de volledige lijst en maakt een diepe kopie. Bronassets en teruggegeven definities wijzigen de gemaakte snapshot niet. Maak die snapshot straks bij matchstart; houd hem buiten de per-tick lookup aanmaakcode.
- `TryGetPrefab(id, out prefab)` koppelt dezelfde stabiele identiteit aan de presentatie. Valideer de catalogus vóór gebruik; indexvolgorde is geen identiteit.

**TD-005: de catalogus is nu aangesloten op solo en multiplayer.** Een Inspectorwijziging aan stats werkt vanaf het starten van een nieuwe match. De standaardcatalogus bevat Orc (50 HP, .9 snelheid) en Skeleton (30 HP, 1.15 snelheid). Beide geven voorlopig 1 killgold, kosten 1 leven bij doorlopen en hebben .15 HP-/snelheidsgroei per ronde. Dit zijn integratiewaarden, geen afgeronde balans.

TD-006: computerwaves gebruiken nu een reproduceerbaar budgetplan met begrensde variatie. `Assets/ValleyTD/Shared/Resources/Monsters/WaveSettings.asset` bepaalt budget, groei, unitcap, typeverdeling en timing. De **Wave**-sectie per monster bepaalt dreigingskosten, gewicht en unlockwave. HP-/snelheidsgroei komt uit de soortconfiguratie en telt mee in de budgetkosten. De oude automatische spawnfrequentiegroei wordt daarbij niet nog eens toegepast. Legacy-coretests en het expliciet uitgeschakelde budgetprofiel behouden de oude spawner. Zie `BALANCE_LAB.md` voor meten en bijstellen.

Type-ID's lopen door de simulatie en netwerksnapshots naar typebewuste actorpools. Orc behoudt zijn loopanimatie; Skeleton heeft een eenvoudige bobfallback, geen nieuw gemaakte rig/loopclip. Beide gebruiken dezelfde schaal-/grondcontactnormalisatie en paletmateriaal.

TD-007/TD-009 activeren later de modusgebonden monstereconomie. De huidige multiplayer-summonknop stuurt nog steeds alleen een orc tegen de bestaande matchprijs. Solo heeft voorlopig geen summonknop. Definitieve prijzen, shop-unlocks en dierrollen zijn balancewerk.

Netwerkprotocol is verhoogd naar 7; oudere builds zijn incompatibel. Host en client vergelijken tevens een gesorteerde hash van de catalogusconfiguraties en prefabnamen plus de wave-instellingen. Dit detecteert verschillende balanswaarden, niet iedere mogelijke wijziging binnen prefab/modelbestanden; gebruik daarvoor dezelfde build/maprevisie. Een andere catalogusvolgorde verandert de hash niet.

## Verificatie

Unity EditMode-suite `ValleyTD.Match.Tests` bevat naast de bestaande matchtests nu catalogustests voor validatie, kopie-isolatie, stabiele identiteit, dubbele IDs en de daadwerkelijk opgeslagen orc-/catalogusassets met prefabresolutie. Resultaten en uitgevoerde controles staan in het TD-003-ticket.

## TD-016 / TD-017 — volledige creaturecatalogus

De actieve catalogus bevat nu **16 soorten: negen monsters en zeven dieren**. Open **Tools → Tower Defense → Creature Catalog** voor previews, zoeken, filters en stats. Zie `CREATURE_CATALOG.md` voor de volledige soortenlijst, profielen en importworkflow. De beschrijving hierboven van de twee soorten hoort bij de eerdere integratiestap.

Lokale, opgeschoonde prefabs staan in `Assets/ValleyTD/Shared/Monsters/Units`. De zeven dieren behouden hun materialen en krijgen looping walkcontrollers. Orc heeft zijn bestaande walkcontroller; de overige acht monsters gebruiken bobbeweging. Presentatie bevat per soort een relatieve schaal en animatiesnelheid. Balans blijft in de versiebeheerbare definitie-assets; `Tools/Monsters/catalogue.json` is uitsluitend een aanmaakmanifest.

Validatie: 48/48 EditMode-tests, runtimecontrole van alle zestien soorten (live/snapshot/pooling, schaal, grondcontact en materialen), solo/menu/multiplayer en een geslaagde Windows-playerbuild. De modusgebonden shops blijven apart gepland.
