# Changelog

| Version | Update Notes |
| --- | --- |
| **0.1.0** | - First public release. Adds configurable hearth sizes and stone costs, scaled fire and refueling effects, world reload support, and optional multiplayer config sync.<br>- Keeps retired sizes available for placed hearths until the last one is dismantled and the world is saved. |
| **0.0.15**<br>`Dev build` | - Moved the Debug category below the other settings and made its logging level an advanced ConfigurationManager option. |
| **0.0.14**<br>`Dev build` | - Added Off, Basic, and Verbose logging under Debug. Basic is the default. |
| **0.0.13**<br>`Dev build` | - Shortened the world reload tooltip.<br>- Logged buildable sizes and costs, saved size snapshots, restored sizes, and the multiplayer sync policy. |
| **0.0.12**<br>`Dev build` | - Clarified in ConfigurationManager and the config file that new sizes appear in the Hammer menu after reloading the world.<br>- Added a log summary of saved hearth sizes and the server sync setting. |
| **0.0.11**<br>`Dev build` | - Stored dimensions on placed hearths so retired sizes can be restored from world saves and forgotten after their last hearth is removed.<br>- Added `ServerSyncAndLock`, enabled by default. |
| **0.0.10**<br>`Dev build` | - Kept existing hearth prefabs when a config reload adds a size, preventing duplicate-prefab errors.<br>- Updated stone costs in place and disabled removed sizes in the Hammer menu. |
| **0.0.9**<br>`Dev build` | - Synced the server's hearth sizes and stone costs through Jötunn and locked the setting for non-admins.<br>- Required matching mod versions on clients and the server.<br>- Added Thunderstore installation and configuration documentation. |
| **0.0.8**<br>`Dev build` | - Added 4×4 to the defaults alongside 4×2 and 2×2.<br>- Scaled the wood-add effect's emission footprint and light. |
| **0.0.7**<br>`Dev build` | - Applied local size changes on world re-entry so testing could continue without restarting Valheim. |
| **0.0.6**<br>`Dev build` | - Scaled refueling effects and removed automatic registration of earlier test sizes. |
| **0.0.5**<br>`Dev build` | - Added configurable footprints and stone costs, with 4×2 and 2×2 as the defaults. |
| **0.0.4**<br>`Dev build` | - Scaled fire and smoke particles and light range with the hearth footprint. |
| **0.0.3**<br>`Dev build` | - Fixed registration in the Hammer menu. |
| **0.0.2**<br>`Dev build` | - Corrected the vanilla hearth prefab lookup and handled missing clones. |
| **0.0.1**<br>`Dev build` | - First local test build with 4×4, 3×3, 2×2, and 1×1 hearth variants. |
