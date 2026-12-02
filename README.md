# New World (PP2)

A .NET 10 console-based fantasy adventure game. Create and customize a character, explore a connected world, complete quests, fight enemies, and progress through dungeons and gauntlets.

## Features

- Main menu for starting or continuing an adventure, character management, options, and exit.
- Character creation and customization, with attributes, races, classes, equipment, and progression.
- World exploration with connected locations, travel, weather, encounters, and quests.
- Turn-based combat with attacks, moves, potions, critical hits, and flee decisions.
- Inventory, shops, equipment, dungeons, and multi-stage gauntlets.
- Save, load, and delete character saves.
- Multiplayer lobby and chat over JSON-lines TCP, with local, LAN, and online connection options.

## Requirements

- .NET 10 SDK

## Run

From the repository root, run:

```powershell
dotnet run --project "New World (PP2).csproj"
```

Follow the on-screen prompts to create or load a character and start exploring. The game is operated through the console menus.

## Multiplayer

- **Local:** Host and join on the same computer using `127.0.0.1`.
- **LAN:** Connect using the host computer's local IP address. Allow the chosen TCP port through the host's firewall.
- **Online:** Connect using a public host name or IP address. The host must expose or forward the chosen TCP port, or use a relay service.

The multiplayer session synchronizes lobby joins and leaves, character data, location IDs, and chat messages. World, combat, inventory, and save operations continue to run locally.

## Project layout

- `Entities/` — Character, item, enemy, quest, and stat models.
- `Services/` — Combat, progression, item generation, dungeons, persistence, multiplayer, and world systems.
- `UI/` — Console menus, character setup, and world navigation.
- `Persistence/` — Save and load functionality.
