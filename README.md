# Drydock
Inventory editor for Space Engineers 2 saves. Works offline on the save files, the game doesn't need to run.

It reads saves with the game's own parser from `VRage.Library.dll` in your install, using the type layout each save stores about itself. Nothing from the game is copied into this repo or shipped with it.

Right now it can:
- list your saves and the items the game knows, with names from its localization
- show the inventories of your character, ships and stations by name, and of every player in a multiplayer world
- set, add and remove items, including power cells and guns with a charge or ammo count you pick
- back up the whole save before every write and put a backup back

It comes as a Windows app and as a command line tool.

## Requirements
- Windows
- .NET 9 SDK, only for the command line tool or building from source
- Space Engineers 2 installed. Steam libraries are found automatically, otherwise set `SE2_GAME_DIR` to the `Game2` folder

## Usage
### App
![A player's consumables with item pictures, amounts and Remove buttons](docs/images/main_player_consumables.png)

![A smelter's input and output shown together](docs/images/main_vessel_smelter.png)

Download `Drydock-<version>-win-x64.zip` from the releases, unzip it anywhere and run `Drydock.exe`. Nothing gets installed. To update, replace the folder.

Pick a save at the top, the newest one loads on start, each with the time it was last saved. The tree on the left groups inventories by ship or station, block and slot, like the game does. Only your own grids and inventories with something in them show by default, `show all` shows the rest. After a load your character's main inventory is open, or whatever you had open when you reload the same save. Pick an inventory and change totals in place, remove items, or add new ones. Pick a block like a smelter to see all its inventories at once, and a battery's cells show as one list. Changes stay pending, marked orange, until you click Save, and the weight and stack bars show where the inventory ends up.

In a multiplayer world the host is `Player` and everyone else `Player 2`, `Player 3` and so on, in the order the save lists them. Grids someone else owns show whose they are, like `Rover (ship, Player 2)`. Hover a player for their identity and user id. If the save's player list can't be read, the status bar says the list was guessed from the characters.

Saves > Save folders adds folders outside the game's own, like a backup copy or the playtest's saves. Their saves list below the game's, each folder under its own divider. A folder can hold several saves or be one. Saves > Copy into game saves copies the picked save into the game's folder so the game can load it, under a free name if one is taken.

The status bar shows your game's version and the save's. A save from a newer game version is marked red with a warning: items that game added may show as ids and slot rules may be off.

Items show with their picture from your game install where Drydock can find one, which is most ores, components and consumables. Right-click a row to copy its name, item key or id, or Ctrl+C to copy the selected rows. The Add item list shows the pictures too, and its search takes names and types, like `schematic` or `ore`.

Power cells, modules and guns keep one row per stack, since each has its own charge or ammo. New ones start full like the game makes them, or as a copy of one you pick, empty, or at a value you type such as 50%. To recharge one you already have, type its new charge or ammo count in its row.

Settings live in `%LocalAppData%\Drydock\settings.json`. A `settings.json` next to `Drydock.exe` overrides it key by key, so a folder on a USB stick carries its own game path and theme. The theme follows Windows unless you set Light or Dark. `SaveFolders` lists the extra save folders. Help > About shows the game version this release was tested with next to yours, and opens the settings and backup folders. Start game launches Space Engineers 2 through Steam and offers to save your pending changes first.

Saving while the game runs is risky: while the game has that world loaded, its next autosave or exit writes over the file and your changes are gone. Drydock asks first. Go ahead only if the game sits at the main menu or has a different world loaded.

### Command line
```
drydock saves
drydock inventories 1
drydock inventories 1 Aquila
drydock items iron
drydock add 1 player "Iron Ore" 500 --dry-run
drydock set 1 player "Rifle Magazine" 99
drydock add 1 "Aquila/Smelter:input" "Iron Ore" 1000
```
Run it with `dotnet run --project src/Drydock.Cli --` in place of `drydock`, or build it and run `drydock.exe`.

`<save>` is the number from `saves` (1 is the newest), a unique part of the save's name, or a folder path.

`saves` lists the extra save folders from the settings below the game's, each under a `-- folder` line, with the game version every save was written with.

In a multiplayer world `player` is the host and `player2`, `player3` the others, as numbered by `inventories`.

The target is `player`, a ship or station name, or `name/block`, with an optional `:slot` such as `player:datapads` or `Smelter:input`. Without a slot the item goes where the game accepts it, so a Medikit for `player` lands in consumables and ore for a smelter in its input. A slot that doesn't take the item is refused with the right one named, `--force` writes it anyway.

Blocks sharing a name on one grid are numbered by their position, like `"Aquila/Cargo Container (2)"`. The numbers only shift when you build or remove a block of that name. The `#number` from `inventories` works too but changes whenever the game saves.

Tools, guns and power modules take one stack per unit, like the game keeps them. New ones copy their extra data (ammo, charge) from one already in the save.

Edits that push an inventory over its weight or stack limit are refused, `--force` writes them anyway. The game itself doesn't stop an overfilled inventory from loading.

What Drydock reads from the game's content is cached in `%LocalAppData%\Drydock\cache` and rebuilt after a game update.

Writing refuses while the game runs. Every write backs up the save folder to `%LocalAppData%\Drydock\backups` first, all files at its top level (subfolders like the game's own autosaves are left out). The newest 20 per save are kept. The app's Backups window puts one back, and backs up the current state before it does.

## How edits work
The parser gives every value its byte range in the decompressed save. An edit splices new bytes into those ranges, fixes the list count, recompresses and recomputes the checksums. The result is parsed again before anything is written.

## Building
```
dotnet test
build/publish.ps1 -Version 0.2.0
```
The script builds the app and command line zips into `artifacts/`.
The save tests use the most recently written save and only read it. Set `DRYDOCK_TEST_SAVE` to a `savegame.vrb` to pick one.

## Disclaimer
Editing saves can break them. Keep backups. Space Engineers 2 is in alpha and the save format can change with any update. Not affiliated with Keen Software House.

## License
AGPL-3.0, see [LICENSE](LICENSE).
