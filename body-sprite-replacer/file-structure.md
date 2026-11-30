# File structure

The mod goes in `BepInEx/plugins`. Custom sprites go in `CustomSprites`. The folder tree has one branch for each species: `Exp`, `Milky`, and `Dune`. Each branch holds a `default` folder and `slot1` to `slot9`.

The menu has three species pages: **Expie**, **Milky**, and **Dune**. A page reads and writes only its own branch. Each page remembers its own slot.

```
BepInEx/
└── plugins/
    ├── body_sprite_replacer.dll
    └── CustomSprites/
        ├── Exp/
        │   ├── default/
        │   │   ├── Body/
        │   │   ├── Head/
        │   │   └── WoundView/
        │   ├── slot1/
        │   │   ├── Body/
        │   │   ├── Head/
        │   │   └── WoundView/
        │   ├── slot2/
        │   ├── ... (up to slot9)
        │   └── backups/
        │       └── slot1_20261118_120000/
        │           ├── Body/
        │           ├── Head/
        │           └── WoundView/
        ├── Milky/
        │   ├── default/
        │   ├── slot1/
        │   ├── ... (up to slot9)
        │   └── backups/
        ├── Dune/
        │   ├── default/
        │   ├── slot1/
        │   ├── ... (up to slot9)
        │   └── backups/
        ├── backups/                 (legacy root location)
        ├── BaseSprites_woundview/
        │   └── BaseSprites/
        │       ├── Experiment_Limb_0_Middle.png
        │       └── ...
        └── mp_cache/
```

## Species branches

- `Exp` is the Experiment species. The menu page label is **Expie**.
- `Milky` is the Milky species.
- `Dune` is the Dune species.

Sprite names in the game use the live species prefix: `experiment*`, `milky*`, or `dune*`. A skin on the Milky or Dune page can also use `experiment*` names. The mod maps those names to the live species names when it loads the folder.

## The default folder

`default` is slot 0. It holds the game's own sprites for that species. **Numpad 0** selects it on the active page. The mod never shares or uploads the `default` folder in multiplayer.

The mod writes new stock sprites to `<species>/default` when it sees them. An existing PNG is never overwritten. Delete one file to get a fresh copy.

## Old folder names

Before the species layout, the folders were `CustomSprites/slot1` to `CustomSprites/slot9` and `CustomSprites/default`. On the first launch, the mod moves these folders into `CustomSprites/Exp`. A folder is not moved when the target already exists. Old `st1` to `st9` names are renamed to `slot1` to `slot9` inside each species branch.

`CustomSprites/backups` stays in its old root location. New backups go to `<species>/backups`.

`CustomSprites/mp_cache` is shared by all species.

## Backups

**Switch** writes a timestamped copy of the target slot to `<species>/backups` before it replaces the slot. The folder name starts with the slot name, for example `slot1_20261118_120000`.

The mod keeps the newest 5 backups for each slot and species. The **Backups kept per slot** setting changes the count. `0` keeps all backups.

## Sprite folders

Each slot can hold a `Body`, a `Head`, and an optional `WoundView` folder.

- `Body` holds the body and limb sprites.
- `Head` holds the head, eye, and face sprites.
- `WoundView` holds the art for the health screen.

### Side sprite files

A `Body` or `Head` PNG can have a `_left` or a `_right` suffix. The suffix selects the facing direction:

```text
Body/
  experimentUpTorso.png
  experimentUpTorso_left.png
  experimentUpTorso_right.png
```

A `Body` PNG can also have a `_front` or a `_back` suffix after the facing. The suffix selects one copy of a limb that the game draws twice. The order is facing, then copy: `experimentFoot_left_front.png`.

A missing side file falls back to the file without a suffix. A skin with no side files works as before. `WoundView` does not use the suffix. The import copies the suffix and keeps the shared name as the sprite name.

Each species `default` folder gets a `_left` and a `_right` template for every Body and Head sprite it holds. `_right` is the stock art. `_left` is the stock art mirrored, which is how the game shows it when the player faces left. Both are templates. A template that is already on disk is never overwritten.

A Body sprite that the game draws on two limbs also gets the four copy templates. The five shared parts are the upper arm, the forearm, the thigh, the crus, and the foot. The mod reads the limb object name to pick the copy:

```text
Body/
  experimentFoot.png
  experimentFoot_left.png
  experimentFoot_right.png
  experimentFoot_left_front.png
  experimentFoot_left_back.png
  experimentFoot_right_front.png
  experimentFoot_right_back.png
```

`_front` is the limb the game calls `FootF`, the character's right foot. `_back` is `FootB`, the left foot. The hands have one sprite each, so they get no copy template.

`CustomSprites/BaseSprites_woundview/BaseSprites` is a reference folder. The mod does not load it.
