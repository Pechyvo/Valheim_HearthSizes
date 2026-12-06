# Hearth Sizes

Fit a hearth into your build without planning the whole room around the vanilla 4×3 footprint. Hearth Sizes adds configurable variants to the Hammer menu. Each variant keeps the vanilla hearth's height, fuel behavior, and Stonecutter requirement. Fire, smoke, and wood-add visuals scale with the footprint.

## Default sizes

| Footprint | Stone |
| --- | ---: |
| 4×4 | 20 |
| 4×2 | 10 |
| 2×2 | 5 |

## Installation

- **Required** — [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/).
- **Optional** — [ConfigurationManager by shudnal](https://thunderstore.io/c/valheim/p/shudnal/ConfigurationManager/) for editing settings in-game.

Install Hearth Sizes in your Valheim mod profile and launch the game in modded mode. Equip the Hammer and search for **Hearth**. You’ll need a nearby Stonecutter to place the new sizes.

## Configuration

After launching the mod once, edit `BepInEx/config/Pechyvo.HearthSizes.cfg` under
`[Hearths]`, or edit the `Variants` field in Valheim Configuration Manager. This example adds a 3×3 hearth:

```ini
Variants = 4x4:20, 4x2:10, 2x2:5, 3x3:12
```

Each entry is `width x depth : stone cost`. Use positive whole numbers for both dimensions and the cost. New sizes and stone costs apply on world reload. In single-player, save the config, return to the main menu, and load the world again. Existing configs keep their current list when you update the mod.

Removing a size from `Variants` hides it from the Hammer menu. Placed hearths
carry their dimensions in the world save, so they can reload after a full
restart. Once the last hearth of a removed size is dismantled and the world is
saved, that world no longer needs the size. When updating from 0.0.10 or earlier,
load and save each world with all of its placed sizes still in the config before
removing any of those sizes.

## Multiplayer

Install the same Hearth Sizes version on the server and every client. The
`[Multiplayer]` setting `ServerSyncAndLock` defaults to `true`. With it enabled,
joining players use the server's buildable sizes and costs, and non-admins have
read-only access to the setting. Set it to `false` to use local build menus.
When sync is off, use matching buildable size lists so everyone can resolve
newly placed variants. The server still sends definitions needed by existing
hearths in the save.

Restart a dedicated server or reload a hosted world after changing server
settings. Players should reconnect after the server reloads.

## Bug reports and suggestions

Found a hearth that doesn't fit, or have an idea for a building improvement? [Open a GitHub issue](https://github.com/Pechyvo/Valheim_HearthSizes/issues).

For bug reports, include the hearth size, your Valheim and Hearth Sizes versions, and the steps to reproduce the issue. If it happened in multiplayer, mention whether server sync was enabled. A screenshot or the relevant lines from `BepInEx/LogOutput.log` helps if you have one. For detailed logs, enable **Advanced** in ConfigurationManager and set **Debug → Logging level** to **Verbose**.

## Source and license

- [Hearth Sizes source on GitHub](https://github.com/Pechyvo/Valheim_HearthSizes)
- [MIT license](https://github.com/Pechyvo/Valheim_HearthSizes/blob/main/LICENSE.md)
