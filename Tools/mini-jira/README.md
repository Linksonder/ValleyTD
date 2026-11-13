# Mini Jira

Een lokaal kanbanbord op Markdown. Node.js 22+, geen database. Alleen bereikbaar op je eigen computer.

## Starten

Vanuit deze folder, eenmalig `npm install`, daarna:

```powershell
npm start
```

Open http://127.0.0.1:3210. Stoppen met Ctrl+C.

Een andere ticketfolder gebruiken (ook een lege folder werkt):

```powershell
node server.js "C:\projecten\mijn-project\tickets"
```

Iedere directe subfolder is een epic. `_epic.md` bevat de epictitel en beschrijving; overige `.md`-bestanden zijn stories. Maak epics en stories via het bord of rechtstreeks als bestanden. Een epic zonder `_epic.md` wordt getoond met zijn foldernaam, maar maak dat bestand aan voordat je via de app nieuwe stories toevoegt.

```markdown
---
id: TD-001
title: Monsters inventariseren
status: ready
order: 10
depends_on: []
---

## Doel

Beschrijf de story hier.
```

Status: `backlog`, `ready`, `doing`, `done`. `order` sorteert kaarten; slepen verandert alleen de status. `depends_on` is voor de planning en blokkeert verslepen niet. Nieuwe stories krijgen automatisch een uniek ST-ID. Onbekende YAML-velden blijven behouden bij een statuswijziging; YAML-opmaak kan daarbij worden genormaliseerd. De body blijft behouden.

Klik op een titel om het volledige Markdown-bestand te bewerken. Foutieve metadata verschijnt als melding op het bord; het bestand blijft intact. Het bord haalt iedere drie seconden wijzigingen op. Onopgeslagen tekst wordt niet automatisch vervangen.

## Gelijktijdig wijzigen

De browser stuurt bij opslaan een inhoudshash mee. Bij een gewijzigde versie weigert de server de oude inhoud; je eigen tekst blijft in de editor staan om te kopiëren. “Nieuwste versie laden” vraagt bevestiging wanneer je eigen wijzigingen hebt. Browserverzoeken worden achter elkaar verwerkt.

Dit is eenvoudige conflictbescherming, geen gezamenlijke teksteditor of bestandslock. Een externe editor kan in het zeer korte moment tussen laatste controle en schrijven nog wijzigen. Git blijft optioneel voor geschiedenis en handmatige diffs; de app voert geen Git-opdrachten uit.

## Valley TD

De veertien stories zijn eenmalig overgenomen uit `../../PLAN_EN_TICKETS.md`. Vanaf nu zijn **de storybestanden leidend voor ticketstatus, uitvoering en ticketnotities**. Het oorspronkelijke document blijft leidend voor spelrichting en open ontwerpvragen. Houd zijn oude ticketoverzicht niet apart bij.

Bij “volgende ticket”: kies een `ready` story, controleer afhankelijkheden, zet hem op `doing`, voer uit en registreer verificatie in de story vóór `done`. Backlog betekent ook dat een ticket nog uitwerking nodig kan hebben. TD-001 is de eerste ready story. Er wordt geen achtergrondagent gestart door het bord.

## Controle

`npm test` test API, creatie, statuswijzigingen, behouden metadata, conflicten tussen browserverzoeken en externe wijzigingen, ongeldige paden en ongeldige tickets.
