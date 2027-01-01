![GitHub Repo stars](https://img.shields.io/github/stars/dogederp/CasultiesUnknown_Player-sprite-replacer?style=plastic)
![GitHub forks](https://img.shields.io/github/forks/dogederp/CasultiesUnknown_Player-sprite-replacer?style=plastic)
![GitHub Release](https://img.shields.io/github/v/release/dogederp/CasultiesUnknown_Player-sprite-replacer?style=plastic)
![GitHub commits since latest release](https://img.shields.io/github/commits-since/dogederp/CasultiesUnknown_Player-sprite-replacer/latest?style=plastic)
![GitHub last commit](https://img.shields.io/github/last-commit/dogederp/CasultiesUnknown_Player-sprite-replacer?style=plastic)
![GitHub License](https://img.shields.io/github/license/dogederp/CasultiesUnknown_Player-sprite-replacer?style=plastic)


# Casualties Unknown - Player Sprite Replacer

A mod for Casualties Unknown that swaps player body/head sprites at runtime using BepInEx.

## Compatibility

- Loader: **BepInEx 5.4.23.5**
- Game version: **1.0.2**
- Optional: **CUCoreLib 1.0.6.1 or newer** for the in-game settings tab and multiplayer. Multiplayer also needs **Casualties Together 5.5.4**. The single-player skin selector works without CUCoreLib.

## About This Project

- If the game creator **Orsoniks** does not want this mod to be public, please contact me and I will take action.

## Installation

### If BepInEx is already installed

1. Open this repository's `body-sprite-replacer/plugins` folder.
2. Drag/copy its contents into your game's BepInEx `plugins` folder.
3. Optional for single-player, required for multiplayer: copy `CUCoreLib.dll` into the same folder. For multiplayer, also install **Casualties Together 5.5.4**.
4. Start the game.

### If BepInEx is not installed yet

- First install BepInEx by following the official instructions:
  - https://docs.bepinex.dev/articles/user_guide/installation/index.html
- After BepInEx is installed, follow the steps above.

## Usage

- Click the **top-left button** in the main menu or the Escape menu.
- The menu uses the game font, text colors, and button style. The mod reads them from the game settings menu at startup.
- The menu has three species pages: **Expie**, **Milky**, and **Dune**. Each page shows a 3 by 3 grid of `slot1` to `slot9`. The **Default (0)** button above the grid selects the stock art.
- **Select** uses an existing slot. **Switch** imports a whole skin folder into that slot.
- **Numpad 0** selects `default`. **Numpad 1 through 9**, the **skin cards**, or the **Active slot** dropdown in the settings tab changes the active slot while you play.
- Each species page remembers its own slot. The mod loads the remembered slot when your body changes species.
- The mod looks for sprites in `CustomSprites/Exp`, `CustomSprites/Milky`, and `CustomSprites/Dune`. Each branch has `default` and `slot1` to `slot9`.
- A slot can also contain a `WoundView` subfolder. The mod replaces the wound screen art with these sprites.
- The mod writes the game's default body, head, and wound-view sprites to `<species>/default` when it sees them. Use this folder as a template. The mod does not overwrite a file that is already there. Delete the folder to get a fresh copy.
- The button is hidden in the wound view, crafting panel, trade menu, and settings menu.
- With CUCoreLib installed, the game's settings menu has a **Skin Replacer** tab with the **Backups kept per slot** and **Active slot** options. The **Active slot** dropdown is local to each player. It is a backup selector. The skin cards and Numpad 0 through 9 are the primary selectors.

### Multiplayer

- Multiplayer uses **Casualties Together 5.5.4** and **CUCoreLib 1.0.6.1** or newer.
- Each player keeps their own species page and slot. The mod shares the chosen skin with the other clients. The host does not change your local choice.
- A client that joins after the game loads receives the skins already in the session.
- `default` is stock art. The mod never uploads or applies it as a shared skin.
- The mod verifies the SHA-256 hash of each skin package. It checks the PNG size and the total pixel budget before it decodes the image, and it limits the zip size, entry count, total size, and compression ratio.
- The host checks the real sender of each skin upload. A client cannot claim another player's client ID.
- The host limits each client to 8 skin uploads in 10 seconds.
- A client that hits the limit gets a chat line and a live countdown in the skin menu. The upload that hits the limit is still shared, so the last skin in the burst is visible to all clients. Repeated attempts increase the pause: 10 seconds, 1 minute, 5 minutes, then 15 minutes.
- The skin menu has **Share: ON/OFF**, **Download: ON/OFF**, and **Clear cache** controls. These settings are local to each player.
- **Share** off removes your skin from the session. **Download** off restores remote bodies and stops new remote skins.
- Remote skins are cached in `BepInEx/plugins/CustomSprites/mp_cache`. A cached skin is not sent again. The cache keeps 64 MB or 32 skins by default. Set `MaxSkinCacheMB` in the BepInEx config to change the size.
- The host can lock skins from the skin menu. A locked client cannot change. A client that joins while locked gets one change. Turning Share off and on does not grant a new change.
- If the host leaves, the session ends. Host migration is not available in Casualties Together 5.5.4.
- The active slot, share, and download settings are local to each player. The CUCoreLib tab has the backup count and the local Active slot dropdown.
- The WoundView stays local.
- Disable ChangeSkinMP and other skin mods before you use this mod in multiplayer.

### Switch and backups

- The **Switch** button asks for a folder that contains `Body`, `Head`, or `WoundView`.
- The mod checks the PNG files and the sprite names before it copies anything.
- An unknown PNG file name gives a warning. The import skips that file and continues.
- An image size that differs from the current slot gives a warning, but the import continues.
- It writes a timestamped backup of the target slot to `CustomSprites/<species>/backups/`.
- It keeps the newest 5 backups for each slot and species. The **Backups kept per slot** setting changes the count. The `BackupCount` entry in `BepInEx/config/com.yourname.spritereplacer.cfg` does the same. `0` keeps all backups. Older backups are deleted.
- It replaces the supplied subfolders and removes old `.txt` files from them.
- If the skin has only a `Body` folder and the Head sprites are inside `Body`, the mod moves them into a new `Head` folder. If it finds no Head sprites, the import stops with an error.
- If the imported skin has no `WoundView` PNG files, the mod removes the slot's `WoundView` folder. The backup keeps it.
- The import result lists all warnings in a scrollable area.

The mod does not create a pause and does not change the time scale.

## Sprite Credits

- `Exp/slot1` contains **Motthew** by **beebigirl**: https://skin.cat-bot.de/?skinid=163
- `Exp/slot2` contains **Milky (alt)** by **beebigirl**: https://skin.cat-bot.de/?skinid=237
- `Exp/slot3` contains **Dune (alt)** by **beebigirl**: https://skin.cat-bot.de/?skinid=226
- The other slots are empty. Add your own sprites there.

## Making Your Own Player Sprites

1. Back up your current `CustomSprites/Exp/slot1/Body` and `CustomSprites/Exp/slot1/Head` folders (or any other slot folder under `Exp`, `Milky`, or `Dune`) first.
2. Edit the images in those folders.
3. Keep the same dimensions/image sizes as the originals. Keep the shared file names.

### Side sprites

You can show a different sprite for each facing direction. Copy a sprite and add `_left` or `_right` to the file name:

```text
Body/
  experimentUpTorso.png          shared sprite, used when no side sprite exists
  experimentUpTorso_left.png     shown when the player faces left
  experimentUpTorso_right.png    shown when the player faces right
```

- `_left` means facing left. It does not mean the left arm.
- A missing side sprite falls back to the shared sprite. A skin with no side sprites behaves as before.
- Draw each side sprite as it appears on screen. The mod cancels the game's body mirror for a side sprite.
- The suffix works in `Body` and `Head`. The `WoundView` folder keeps the plain names.
- The slot preview uses the shared head sprite. The side art shows in the game.
- Every `default` folder has a `_left` and a `_right` template for each Body and Head sprite. `_right` is the stock art. `_left` is the mirrored stock art. Copy both into a slot and edit them. The import keeps the suffix.

### Per-limb sprites

The game draws five body sprites on two limbs each: the upper arm, the forearm, the thigh, the crus, and the foot. Add `_front` or `_back` after the facing to give each copy its own art:

```text
Body/
  experimentFoot.png                     shared, both feet
  experimentFoot_left.png                facing left, both feet
  experimentFoot_left_front.png          facing left, one foot
  experimentFoot_left_back.png           facing left, the other foot
```

- `_front` is the limb the game calls `FootF`, the character's right foot.
- `_back` is `FootB`, the character's left foot.
- A missing file falls back to the facing file, then to the copy file, then to the shared file.
- The copy suffix works in `Body`. A Head sprite has one copy.
- The `default/Body` folder has all four facing and copy templates for the five shared parts.
- The hands already have one sprite each: `experimentHandF` and `experimentHandB`. They need no copy suffix.

A different image size is allowed. The mod shows a warning, and the sprite can look larger or smaller in the game.

### Per-skin scale (width / height) and hitbox

Each slot can resize its sprites with a `scale.txt` file in the slot folder, next to `Body`/`Head`:

```text
CustomSprites/Exp/slot1/
  scale.txt
  Body/...
  Head/...
```

```text
# one key=value per line, # starts a comment
scaleX=1.5     # width multiplier, 1.0 = stock size (aliases: width, widthScale)
scaleY=0.8     # height multiplier (aliases: height, heightScale)
hitbox=true    # also resize the body hitbox by the same factors
```

- `scaleX`/`scaleY` are clamped to 0.05–20. The sprites are resampled at load, so the size applies to the body, the head, side sprites, and the slot preview. The `WoundView` keeps its original size.
- `hitbox=true` also scales the body collider (`Body.col`) by the same factors, so the hitbox matches the bigger or smaller sprite. The game reapplies the collider size from its internal base size every physics frame, so the mod writes that base size and the crouch shrink stays proportional. Switching back to `default` (or a slot without `hitbox=true`) restores the original hitbox.
- Use the **Scale** button on a skin card in the menu to edit these values without touching the file. **Save** writes `scale.txt` and reloads the slot when it is active; **Reset** deletes the file.
- A `scale.txt` inside a folder you import with **Switch** is copied into the slot. A backup of the slot also keeps its `scale.txt`.
- In multiplayer the `scale.txt` is included in the shared skin package, so other players see the same sprite size. The hitbox change stays local to your own body.

The nosebleed sprite is optional. Put `experimentNosebleed.png` in the slot's `Head` folder to change it. If the file is absent, the game default stays.

You can also use **Switch** to import a prepared skin folder. The folder must contain a `Body`, `Head`, or `WoundView` subfolder. The PNG file names must match the game sprites exactly. The importer warns about missing names.

The `WoundView` folder holds the art for the health screen: the body image, the limb outlines, and the limb wound layers. Copy the file names from `CustomSprites/Exp/default/WoundView`.

`CustomSprites/BaseSprites_woundview/BaseSprites` is a reference folder. It holds 30 PNGs of the game's wound-view art. The mod does not load this folder. Do not copy its file names. Use the names in `CustomSprites/Exp/default/WoundView`.

The game tints the wound view layers at runtime: the outline layer gets a white to red tint, and the inner layer gets a black to red tint. The mod turns off the tint of an inner layer when its PNG has colors, so custom colors show. A white inner mask keeps the game tint.

## Finding sprites

Links that have more custom sprites that I currently know of:

https://skin.cat-bot.de/

https://github.com/Paili-16/Scav-Prototype-The-Characters-Skins


## Notes

- Editing `sharedassets1.assets` is **not** needed for this mod.

## Credits

- Main idea of switching sprites using numpad thanks to rusiber1231 ([#1](https://github.com/dogederp/CasultiesUnknown_Player-sprite-replacer/issues/1))

## Contributing / Support

- I am open to pull requests to improve the code.
- Feel free to open an issue for questions or concerns.
- Please consider giving this repository a star if you find it useful!
- Buy me a coffee: https://buymeacoffee.com/dogederp

## Star History

<a href="https://www.star-history.com/?repos=dogederp%2FCasultiesUnknown_Player-sprite-replacer&type=date&legend=top-left">
 <picture>
   <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=dogederp/CasultiesUnknown_Player-sprite-replacer&type=date&theme=dark&legend=top-left" />
   <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=dogederp/CasultiesUnknown_Player-sprite-replacer&type=date&legend=top-left" />
   <img alt="Star History Chart" src="https://api.star-history.com/chart?repos=dogederp/CasultiesUnknown_Player-sprite-replacer&type=date&legend=top-left" />
 </picture>
</a>


## Looking for an alternative?

I found out about this project, give it a spin if my mod doesn't work out for you:

https://github.com/05126619z/ChangeSkin

