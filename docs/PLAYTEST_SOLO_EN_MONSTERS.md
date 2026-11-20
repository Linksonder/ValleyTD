# Playtest — gedeelde solo en twee monstertypes

TD-015 en TD-005, 13 november 2026. Update TD-004/TD-006: zie `BALANCE_LAB.md` voor de balance-testmodus en nieuwe budgetwaves. De eerste integratie hieronder gebruikte afwisseling; de actuele waves variëren met seed, typebudgetten en spawnjitter.

## Starten

1. Open `Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity` en druk Play. Als de Gameview klein is: dubbelklik het Game-tabblad om het te vergroten; anders kan de onderste menuknop buiten beeld vallen.
2. Kies **Solo**. Je ziet één speler, levens/gold, rondeklok en torenshop. De offensieve summonknop is verborgen.
3. Eerste fight begint na de bestaande 20 seconden Build + 3 seconden overgang. Daarna komen om en om een orc en een skeleton. Er hoeft niets gekocht te worden om beide types te zien.
4. Bouw torens/hoogtes en kijk naar schade, killgold en doorlopers. Resterende monsters bewegen en torens blijven schieten tijdens de bouwpauze. De klok wacht niet op een leeg bord.
5. Kies **Verlaat match**, daarna **Jij + 7 bots**. Klik spelerskaarten om andere boards te bekijken en terug te gaan. Beide types moeten hun juiste model en HP-balk houden.

Direct Play in `TowerDefenseMap.unity` start dezelfde solo-engine. De oude eindeloze route-preview staat tijdens de match uit.

## Balans proberen

Stop Play, open `Assets/ValleyTD/Shared/Resources/Monsters/Orc.asset` of `Skeleton.asset`, verander HP/snelheid/killgold/lekschade en start opnieuw. Stats worden bij matchstart gekopieerd; een bestaande match verandert dus niet halverwege door Inspector-edits. Git kan de leesbare .asset-diff tonen; neem de .meta-bestanden mee.

- Orc: 50 HP, .9 snelheid, loopanimatie.
- Skeleton: 30 HP, 1.15 snelheid, eenvoudige bobbeweging omdat het pack geen loopclip heeft.
- Beide voorlopig 1 killgold en 1 leven bij doorlopen; eigen HP-/snelheidsgroei .15.

Let vooral op: zijn de types herkenbaar, staan hun voeten goed, voelt de skeletonbeweging acceptabel, werken torens tegen beide, en klopt het beeld na een paar keer van board wisselen?

## Wat nog later komt

Dit is de technische integratieversie: nog geen balanced random waves, nieuwe monstershop/passive income, soloaankopen die terugkeren, highscore-opslag of echte game-over/winnaar. Bij nul levens loopt de huidige testmatch door. Oude multiplayerbuilds gebruiken protocol 6 en kunnen niet deelnemen aan deze versie (protocol 7); bouw alle peers opnieuw met dezelfde assets/configuratie.

## Uitgevoerde controles

37 geslaagde EditMode-tests, scene-smoke voor solo/menu/drie spelers, direct-scene-solo en twee aparte host/client-playerprocessen op localhost. Snapshot-ID's, modelkeuze, typebewuste pools, orccontroller en modelnormalisatie zijn gecontroleerd. Testhelper staat in `Tools/Validation/MatchSmoke.cs` en wordt alleen in de geïsoleerde validatiekopie als Editor-script gebruikt; hij wijzigt de hoofdscene niet.
