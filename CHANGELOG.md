# Changelog

## Unreleased
- Charge of power cells and modules and ammo of guns can be typed right in the row, no more removing a cell to add a full one
- The Add item search finds items by type too, so "schematic" lists every block schematic, and each item says what it is
- Rifle and Pistol Magazine and the Gatling Ammo Box have their picture, and the rifle no longer shows its magazine's

## 0.4.0 (2026-12-11)
Multiplayer worlds and save folders.

- Reads saves from game version 4.2 (the public playtest), which renamed the entity type, and finds the player in worlds created on newer builds
- Multiplayer worlds show every player: the host as Player, the others as Player 2, Player 3 and so on, with their ids on hover. Grids owned by another player say whose they are and can be edited like your own. On the command line they are `player2`, `player3`
- Saves > Save folders adds folders outside the game's own, their saves list below a divider per folder. Saves > Copy into game saves copies one into the game's folder
- The save picker shows when each save was last written
- After a load the player's main inventory opens, or what was open before when reloading the same save
- The status bar shows your game's version and the save's, red with a warning when the save comes from a newer game
- Backups of two saves with the same name in different folders stay apart
- The release is one exe instead of about 400 files, the zip drops from 59 to 51 MB
- Footer wording says what it means: "No changes pending", "Game closed, safe to save" or "Game running, save only from its main menu", and saving tells the time and that the version before is in Backups
- Save dates line up on the right of the picker
- Tested with game version 4.1.1.90

## 0.3.3 (2026-11-21)
- Pictures for Titanium Blades, Turbine Blades, Construction Component and Stone, matched by near names. 100 of 123 items have one now
- Screenshots in the README

## 0.3.2 (2026-11-21)
- Remove works on every row, so consumables, datapads and other totals go away in one click
- Clicking a block shows all its inventories at once, like a smelter's input and output, each with its own bars and Add item button
- Blocks whose slots hold one stack each, like batteries, show as one list with the slot named on each row
- Lines between rows and sections
- Datapads stored in subfolders get the datapad picture too

## 0.3.1 (2026-11-21)
- Start game button, launches Space Engineers 2 through Steam and offers to save pending changes first
- The Add item list shows each item's picture and key
- Datapads show the plain datapad picture instead of none
- A block with a single inventory, like a connector's ejector, opens straight to its contents
- About works without its logo file next to the exe, and says so when Windows can't open a link or folder
- Restore checks whether the game runs at the moment you click

## 0.3.0 (2026-11-20)
Polishes the app.

- Rows show the item's picture from your game install where Drydock finds one (most ores, components and consumables), its name with the item key smaller underneath, amount and mass side by side, and a status of edited, removed or new
- Right-click a row to copy its name, item key, id or the whole row, Ctrl+C copies the selected rows
- App icon and a Help > About window with the version, links to the source, bug reports and license, the game version this release was tested with next to yours, and buttons to open the settings and backup folders
- Saving or restoring while the game runs now explains why that is risky and asks once instead of refusing. Nothing remembers the answer. The command line tool still refuses, and now says why
- Tested with game version 4.0.0.3169

## 0.2.0 (2026-11-20)
Adds a Windows app next to the command line tool.

- Portable app: unzip and run `Drydock.exe`, nothing gets installed
- Inventories in a tree by ship or station, block and slot, with a filter and "show all" for other grids and empty inventories
- Edit totals in place, remove single stacks and add items. Changes stay pending until you save, with weight and stack bars showing where the inventory ends up
- Power cells, modules and guns get a row per stack. New ones start new, as a copy of a stack you pick, empty, or at a charge or ammo count you type
- Amounts take either decimal mark, so `1,5` and `1.5` both work
- Save refuses while the game runs, offers a reload when the game saved the world in the meantime, and lists every change past the game's limits before writing anyway
- Backups now hold all files at the top of the save folder, not only `savegame.vrb`, and the newest 20 per save are kept. This applies to the command line tool too
- Backups window to put a backup back, which backs up the current state first. Works for a save that no longer loads
- Light, dark or system theme, settings in `%LocalAppData%\Drydock\settings.json` with an optional `settings.json` next to the exe that overrides it
- Command line: over-capacity messages for block inventories no longer crash

## 0.1.0 (2026-11-20)
First release, a command line tool.

- List your saves, newest first, and pick one by number, part of its name or folder
- List the items the game knows, with names from its localization
- List the inventories of your character, ships and stations by grid, block and slot name
- Set, add and remove items. Items go to the slot that takes them, and tools, guns and power modules stay one per stack like in the game
- Refuse edits over an inventory's weight or stack limit, `--force` writes them anyway
- Refuse to write while the game runs, back up `savegame.vrb` before every write
- Cache what is read from the game's content, rebuilt after a game update
