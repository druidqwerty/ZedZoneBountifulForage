[![Support development](https://raw.githubusercontent.com/druidqwerty/ZedZoneBountifulForage/89daa415a54ddf21e9c8bbd0754570c61960e23d/docs/banner.png)](https://boosty.to/lrgpp)

**Specially made by request for user: `6VaN4!K96`**

Enjoy the mod? [Support development on Boosty](https://boosty.to/lrgpp).

[Русская версия (README_RU.md)](README_RU.md) · [中文说明 (README_CN.md)](README_CN.md) · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3846246207)

# ZED ZONE: Bountiful Forage (`v1.0.1`)

A BepInEx 6 IL2CPP code mod for **ZED ZONE** that makes foraging wild berries, herbs, and bushes logical: instead of getting only 1 berry from an entire bush, each plant drops a configurable random amount (default **`3–7`**) — while **permanently protecting Radiant Fruit (`ID 1000`) at vanilla `1`**.

## Features

- **Wild Berry Bushes (`Cranberry` ID `21`, `Blueberry` ID `22`):** yields a random **`3–7`** berries per bush by default (vanilla: `1`), configurable from `1` to `30`.
- **Wild Herbs & Fibre Plants (`Prunella` ID `23`, `Ramie` ID `20`):** yields a configurable random **`3–7`** items per plant (vanilla: `1` Prunella / fixed `4` Plant Fibre).
- **Regular Bushes (`Bush` ID `0`):** hand-collecting rolls an independent random **`3–7`** count for each resource (`Wood`, `Twig`, `Plant Fibre`, vanilla: `2/2/2`). An optional toggle (`ApplyToBushChopping`, default `true`) also applies the same range when chopping bushes with tools/weapons; trees, furniture, and all other terrain objects remain 100% vanilla.
- **Radiant Fruit Permanently Protected:** `Radiant Fruit` (TerrainObject `ID 1000`, Item `ID 208`) is hardcoded as protected and can **never** be modified by any preset, UI slider, or config edit — it always yields strictly **`1`** fruit.
- **In-Game Settings Menu (`F11`):**
  - Live last-harvest readout & session counter.
  - 5 quick presets (`1 Vanilla`, `2–4`, `3–7`, `5–10`, `8–15`).
  - Independent enable toggles and `Min`/`Max` sliders (`1..30`) with `-`/`+` buttons for Berries, Herbs, and Bushes.
  - Instant `RU` / `EN` / `ZH` language switcher, automatic 1080p–4K DPI scaling, player mouse/attack input gating under the window, instant apply & auto-save without restarting.
- **Config File:** `BepInEx/config/com.druid.zedzone.bountifulforage.cfg` (including customizable `MenuHotkey`).
- **Accurate Side Pickup Notifications (`v1.0.1`):** fixes ZED ZONE's same-frame toast deduplication so the side pickup notification displays the real harvested count (e.g. `x5`, `x4`, cumulative `x8`) matching what actually entered your inventory, with clean single SFX and zero message log spam.
- **Safe Overflow & Multiplayer Compatible:** uses native `TryAddItemToCharacter(..., dropOnFail: true)` and `NetTerrainSync.ReportRemoved`; overflow items drop safely at your feet if your inventory is full.

## Preview

![In-Game Settings Menu (EN)](docs/menu_en.png)

## Installation

1. Install the third-party **[ZED ZONE Code Mod Loader](https://steamcommunity.com/sharedfiles/filedetails/?id=3834614258)** and run its `install.cmd` once (Code Mod Loader is not a mod by `druidqwerty`).
2. Either:
   - Subscribe on **[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3846246207)**, **or**
   - Download `ZedZoneBountifulForage-1.0.1.zip` from [GitHub Releases](https://github.com/druidqwerty/ZedZoneBountifulForage/releases) and extract `BountifulForage/` into `<ZED ZONE>\Mods\`.
3. Launch the game via Steam and press **`F11`** in-game to customize ranges at any time.

## Verification (`v1.0.1`, ZED ZONE Patch `1.0.22`)

- **Harmony patches:** `11/11` applied, `failed=0`, `Assembly-CSharp` `AssemblyRef` normalized to `0.0.0.0`, zero mod errors in `BepInEx\LogOutput.log` and `Player.log`.
- **Headless engine suite:** `34/34` PASS (`357` terrain attrs verified, `1000`-roll `3..7` inclusive bounds, independent per-resource bush rolls, Radiant Fruit hard protection under extreme `10–20` settings, RU/EN/ZH i18n coverage).
- **Live graphical `Gaming` world suite (isolated save lab):** `18/18` PASS — real `TerrainObject_Plant.PickPlant`, `TerrainObject_Collectible.OnCollectActionFinish`, and `TerrainObject.GenerateDestroyedItems` calls verified against real inventory & ground deltas and live `SystemNotificationPanel` side toast counters (`[Cranberries] x5` → cumulative `x8`, `[Wood] x4`, `[Twig] x4`, `[Plant Fibre] x10`, **Radiant Fruit strictly `+1` / `repeat=1` under `12–20` preset**), `attr.outputItemList` restored after every harvest, visual PNG verification of side notifications and `F11` UI in `RU`/`EN`/`ZH` with `0` UI errors.
- **Save-Guard:** `8,386 / 8,386` real `GameData` files unchanged byte-for-byte.

## My Mods for ZED ZONE

- [ZED ZONE: Smart Companions](https://steamcommunity.com/sharedfiles/filedetails/?id=3836613312) — tactical squad AI, base logistics, and autonomous companion survival.
- [ZED ZONE: Versatile Axes](https://steamcommunity.com/sharedfiles/filedetails/?id=3843814457) — Fire Axe & Multi Axe with BLUNT, CHOP, and DIG tool efficiency.
- [ZED ZONE: Swift Crouch](https://steamcommunity.com/sharedfiles/filedetails/?id=3844069315) — balanced crouch speed boost with in-game F10 menu.
- [ZED ZONE: Tactical Patrol Backpack Addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3844114022) — 20x100 tabs + full RU translation for vanilla Patrol Backpack (ID 513).
- [ZED ZONE: Expanded Portable Appliances](https://steamcommunity.com/sharedfiles/filedetails/?id=3844189237) — expands portable mini fridge and chargers to 20x26.
- [ZED ZONE: Russian Translation Pack (4 Mods in 1)](https://steamcommunity.com/sharedfiles/filedetails/?id=3845644311) — all-in-one Russian translation and EN/RU fix pack for popular community mods.

Mod ID: `com.druid.zedzone.bountifulforage` · Steam Workshop: `3846246207`

© 2026 druidqwerty. MIT License. Free and open source; AI-assisted code, direction and testing by druid.
