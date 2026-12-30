# GiveMC

Give your MC to a friend in Content Warning, and scroll in the shop.

**MC Giver**, $0 in the shop under Gadgets:

- Look at a teammate and hold left click for a second to give them MC.
- Right click changes the amount: 10, 50, 100, 250, 500, 1000, 5000 or all you have.
- You only pay once your friend's game says the MC arrived.

**Shop scrolling**

The shop screen has room for 8 items. With mods there are more, and the rest ended up behind the order panel. Look at the screen and turn the mouse wheel to see them all.

## Who needs it

**Everyone in the lobby**, with the same version and price. The MC Giver is a new item.

## Install

1. Download `GiveMC.zip` from the [latest release](https://github.com/chaz434343434/ContentWarning-GiveMC/releases/latest).
2. Unzip it into the `Plugins` folder inside the game's folder (make the folder if it isn't there). You should end up with `Content Warning\Plugins\GiveMC\GiveMC.dll`.
3. Start the game.

## Updates

When the main menu opens, the mod asks GitHub for a newer release, downloads it and tells you to restart the game. Your `config.txt` is never changed. To turn this off, put `AutoUpdate=false` in `config.txt`.

## Build

`build.ps1` needs only Windows and the game. `build.ps1 -Install` also copies the mod into the game. To publish a version, raise the number in `src/ModInfo.cs`, commit, push and run `release.ps1`.

This is an unofficial fan mod, not made by or connected to Landfall.
