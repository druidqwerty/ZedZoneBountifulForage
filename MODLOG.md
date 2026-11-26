# Bountiful Forage (`com.druid.zedzone.bountifulforage`) — MODLOG

## 1.0.1 — 2026-11-26
- **Фикс бокового счётчика оповещений подбора (`ForageNotificationTracker.cs`):**
  - **Причина:** нативный `SystemNotificationPanel.ShowNotification` отсекает одинаковые строки в одном кадре через `notificationTempSet` (очищается 1 раз за кадр в `Update()`). При сборе куста (`TerrainObject_Plant.PickPlant` / `TerrainObject_Collectible.OnCollectActionFinish`) все 3–7 вызовов `GameController.TryAddItemToCharacter` выполнялись в одном кадре, поэтому 2-й и последующие вызовы глотались `notificationTempSet` и боковое оповещение показывало обычную строку без множителя (`xN`), хотя в инвентарь падал весь объём.
  - **Решение:** добавлен 11-й Harmony-патч `GameController.TryAddItemToCharacter` (примитивный ABI `ptr, ptr, bool, bool -> bool`, без структур и без патча `Nullable<Color>`), активный строго внутри области сбора `PickPlant` / `OnCollectActionFinish`:
    - Первый предмет каждого типа проходит нативно (создаёт/увеличивает плашку, 1× SFX, 1 строка лога), из `notificationTempSet` снимается точный локализованный ключ.
    - Предметы `2..N` подавляют дубль звука и спам строк, считая только реально добавленные в инвентарь (`__result == true`).
    - В `Finalizer` вызывается нативный `SystemNotificationUI.AddRepeat()` с накопленным `repeatCount` (точное отображение `x5`, `x4`, накопительное сложение `5+3 -> x8` при сборе подряд, нативная ширина плашки и 1 подсветка), а строка в `InformationMassagePanel` сводится к одному итоговому `... xN`.
    - При частичном переполнении инвентаря (например, 2 влезло, 3 упало на землю) боковое оповещение показывает точное число попавших в инвентарь (`x2`) и 1× «Инвентарь полон».
    - **Сияющий плод (`ID 1000` / предмет `208`)** не попадает в область подмены и остаётся строго нативным `1` шт.
- **Верификация (`v1.0.1`, ZED ZONE патч `1.0.22`):**
  - Замороженная сборка `BountifulForage.dll`: SHA-256 `dd602f15f11730c7129c556250e828ce89c6a8c9c3905937e438554701b90539` (`Assembly-CSharp` ref `0.0.0.0`).
  - **11/11** Harmony-патчей (`failed=0`), `0` ошибок `BountifulForage` в логах.
  - **Фаза 1 (Headless):** **34/34** PASS.
  - **Фаза 2 (живой мир `Gaming`):** **18/18** PASS — подтверждены реальные боковые оповещения `SystemNotificationPanel`: `[Cranberries] added to inventory x5` → второй куст `+3` → `x8`, `[Blueberry] added to inventory x10` (`3+7`), `[Prunella] added to inventory x5`, `[Wood] added to inventory x4`, `[Twig] added to inventory x4`, `[Plant Fibre] added to inventory x10` (`6+4`), **`[Radiant Fruit] added to inventory` (строго `repeat=1`)**; визуальная проверка `notifications_proof.png` (`RU`/`EN`/`ZH` меню `errors=0`).
  - **Save-Guard:** `8 386 / 8 386` файлов `GameData` побайтово неизменны (`temp_artifacts: []`).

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
