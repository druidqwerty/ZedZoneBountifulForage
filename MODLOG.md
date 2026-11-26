# Bountiful Forage (`com.druid.zedzone.bountifulforage`) — MODLOG

## 1.0.0 — 2026-11-26
- **Заказчик:** специально по заказу для пользователя `6VaN4!K96`.
- **Цель:** сделать лутание диких кустов ягод, травяных кустов и обычных кустов в ZED ZONE логичным — настраиваемый случайный выход **`3–7` шт.** (по умолчанию) вместо ванильной 1 штуки, при **жёсткой неизменяемой защите Сияющего плода (`ID 1000` / предмет `208`)**, который всегда остаётся строго `1` шт. как в ванилле.
- **Проверенные ID ZED ZONE (патч `1.0.22`, `GameController.terrainObjectAttrDic`):**
  - `21` (`cranberry`, Клюква, `TerrainObject_Plant`) → предмет `201` (`Cranberries`, ваниль `1` → мод `3–7`).
  - `22` (`blue berry`, Черника, `TerrainObject_Plant`) → предмет `202` (`Blueberry`, ваниль `1` → мод `3–7`).
  - `23` (`prunella`, Черноголовка, `TerrainObject_Plant`) → предмет `203` (`Prunella`, ваниль `1` → мод `3–7`).
  - `20` (`ramie`, Рами, `TerrainObject_Plant`) → предмет `23` (`Plant Fibre`, ваниль `4` → мод `3–7`).
  - `0` (`bush`, Куст, `TerrainObject_Collectible`) → предметы `0` (`Wood`), `20` (`Twig`), `23` (`Plant Fibre`) — ваниль `2+2+2` → мод `3–7` независимо для каждого ресурса (работает при ручном сборе и опционально при рубке куста).
  - `1000` (`radiant fruit `, Сияющий плод, `TerrainObject_Plant`) → предмет `208` (`Radiant Fruit`) — **жёстко защищён от любых изменений** по `attrId == 1000` и `itemId == 208` (всегда ровно `1` шт.).
- **Реализованные патчи (10 целей Harmony через `SafeHarmonyPatcher`, `Assembly-CSharp` `AssemblyRef` нормализован в `0.0.0.0`):**
  1. `TerrainObject_Plant.PickPlant` (Prefix + Finalizer с временной подменой `attr.outputItemList` и гарантированным восстановлением; защита от `/OPT:ICF` через `TryCast<TerrainObject_Plant>()`).
  2. `TerrainObject_Collectible.OnCollectActionFinish` (Prefix + Finalizer с `TryCast<TerrainObject_Collectible>()`).
  3. `TerrainObject.GenerateDestroyedItems` (Prefix + Finalizer строго для `attr.id == 0` при `ApplyToBushChopping = true`; деревья, мебель и прочие объекты не затрагиваются).
  4. `CharacterInput.CanPressMouse` / `CanControlMouseActions` / `UpdateCameraZoom` и `HumanCharacterController.Fire` / `Fire_Gun` / `MeleeAttack` / `OnMeleeWeaponFireHold` — перехват ввода игрока под открытым окном настроек `F11`.
- **Интерфейс и конфигурация:**
  - Внутриигровое окно настроек **`F11`** (EN / RU / ZH, автоопределение языка, адаптивный масштаб `1080p–4K`, перетаскивание, кастомные целочисленные ползунки с `-`/`+` без stripped `GUI.HorizontalSlider`, 5 пресетов `1`, `2–4`, `3–7`, `5–10`, `8–15`, раздельные диапазоны `1..30` для Ягод, Трав и Кустов, тумблер рубки кустов, живая телеметрия последнего сбора, плашка защиты Сияющего плода, мгновенное применение и автосохранение).
  - Конфиг-файл: `BepInEx\config\com.druid.zedzone.bountifulforage.cfg`.
- **Верификация (`2026-11-26`, ZED ZONE `1.0.22`, BepInEx 6 IL2CPP, рядом со `SmartCompanions`, `VersatileAxes`, `SwiftCrouch`, `PatrolBackpackAddon`, `ExpandedAppliances`, `RussianModPack`):**
  - Замороженная сборка `BountifulForage.dll`: SHA-256 `62a29caa780685ef6e52c2b0d9611e4152bb047408ab0a6c35483ae445b34cfc` (`Assembly-CSharp` ref `0.0.0.0`).
  - **10/10** Harmony-патчей применены без ошибок (`failed=0`), `0` ошибок `BountifulForage` в `BepInEx\LogOutput.log` и `Player.log`.
  - **Фаза 1 (движковый набор, `ZTestBountifulForage`):** **34/34** PASS (классификация, живая БД `357` объектов, жёсткая защита Сияющего плода по `attrId=1000` и `itemId=208` даже при пресете `10–20`, распределение 1000 роллов `3..7` inclusive, независимый рандом ресурсов куста, тумблер рубки, кламп/нормализация, i18n RU/EN/ZH, сброс конфига).
  - **Фаза 2 (живой графический мир `Gaming` на изолированной копии сохранения):** **15/15** PASS (реальные вызовы `PickPlant`, `OnCollectActionFinish` и `GenerateDestroyedItems` с подсчётом фактической дельты предметов в инвентаре игрока и на земле: Клюква `+5`, Черника `+6`, Черноголовка `+5`, Рами `+6`, **Сияющий плод строго `+1` при пресете `12–20`**, Куст подбор `+4/+4/+4`, Куст рубка Вкл `+5/+5/+5`, Куст рубка Выкл ваниль `+2/+2/+2`, восстановление `attr.outputItemList` после каждого сбора, визуальная проверка скриншотов `menu_ru.png`, `menu_en.png`, `menu_zh.png` с `0` UI-ошибок).
  - **Save-Guard:** `8 386 / 8 386` файлов `GameData` побайтово неизменны (`temp_artifacts: []`).
