using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using ZedZone.BountifulForage;

namespace ZTestBountifulForage
{
    [BepInPlugin("com.druid.zedzone.ztestbountifulforage", "ZTestBountifulForage", "1.0.0")]
    [BepInDependency(BountifulForagePlugin.PluginGuid)]
    public class TestHarnessPlugin : BasePlugin
    {
        internal static string ReportPath = @"F:\DeepSeek Harness workflows\MODS\projects\zedzone-bountiful-forage\tools\TestHarness\report.json";
        internal static string LiveReportPath = @"F:\DeepSeek Harness workflows\MODS\projects\zedzone-bountiful-forage\tools\TestHarness\live-report.json";
        internal static string ScreenshotDir = @"F:\DeepSeek Harness workflows\MODS\projects\zedzone-bountiful-forage\tools\TestHarness\screenshots";
        internal static string Lab;
        internal static string Original;
        internal static string OriginalBackslash;
        internal static string OriginalForward;
        internal static bool IsLiveLab;

        public override void Load()
        {
            var args = Environment.GetCommandLineArgs();
            var labArg = args.FirstOrDefault(a => a.StartsWith("--bf-live-lab=", StringComparison.OrdinalIgnoreCase));
            if (labArg != null)
            {
                IsLiveLab = true;
                Lab = Path.GetFullPath(labArg.Substring("--bf-live-lab=".Length)).TrimEnd('\\', '/');
                Original = Application.persistentDataPath;
                OriginalBackslash = Path.GetFullPath(Original).TrimEnd('\\', '/');
                OriginalForward = OriginalBackslash.Replace('\\', '/');
                Application.runInBackground = true;
                Directory.CreateDirectory(ScreenshotDir);
                new Harmony("com.druid.zedzone.ztestbountifulforage.live").PatchAll(typeof(TestHarnessPlugin).Assembly);
                AddComponent<LiveWorldRunner>();
                Log.LogInfo("[ZTestBountifulForage] Loaded in LIVE WORLD mode: " + Lab);
            }
            else
            {
                AddComponent<HeadlessSuiteRunner>();
                Log.LogInfo("[ZTestBountifulForage] Loaded in HEADLESS SUITE mode.");
            }
        }
    }

    [HarmonyPatch]
    internal static class RedirectSavePaths
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            if (!TestHarnessPlugin.IsLiveLab) yield break;
            foreach (var m in typeof(GameConfigs).GetProperties(BindingFlags.Static | BindingFlags.Public)
                .Where(p => p.PropertyType == typeof(string) && p.Name.EndsWith("Path") && p.GetMethod != null && p.SetMethod == null)
                .Select(p => p.GetMethod))
            {
                yield return m;
            }
        }

        static void Postfix(ref string __result)
        {
            if (!TestHarnessPlugin.IsLiveLab || string.IsNullOrEmpty(__result)) return;
            if (__result.StartsWith(TestHarnessPlugin.OriginalBackslash, StringComparison.OrdinalIgnoreCase))
                __result = TestHarnessPlugin.Lab + __result.Substring(TestHarnessPlugin.OriginalBackslash.Length);
            else if (__result.StartsWith(TestHarnessPlugin.OriginalForward, StringComparison.OrdinalIgnoreCase))
                __result = TestHarnessPlugin.Lab + __result.Substring(TestHarnessPlugin.OriginalForward.Length);
            else if (__result.StartsWith(TestHarnessPlugin.Original, StringComparison.OrdinalIgnoreCase))
                __result = TestHarnessPlugin.Lab + __result.Substring(TestHarnessPlugin.Original.Length);
        }
    }

    [HarmonyPatch(typeof(SteamCloudManager), nameof(SteamCloudManager.SteamCloudSave))]
    internal static class BlockCloudSave
    {
        static bool Prefix() => !TestHarnessPlugin.IsLiveLab;
    }

    [HarmonyPatch(typeof(GameController), nameof(GameController.UpdateFocusAutoPause))]
    internal static class KeepUnfocusedRunning
    {
        static void Prefix(ref bool hasFocus)
        {
            if (TestHarnessPlugin.IsLiveLab) hasFocus = true;
        }
    }

    [HarmonyPatch(typeof(Time), "set_timeScale")]
    internal static class PinTimeScale
    {
        static void Prefix(ref float value)
        {
            if (TestHarnessPlugin.IsLiveLab && LiveWorldRunner.WorldReady && value < 1f)
                value = 1f;
        }
    }

    public class HeadlessSuiteRunner : MonoBehaviour
    {
        public HeadlessSuiteRunner(IntPtr ptr) : base(ptr) { }

        private bool _done;
        private int _frames;
        private readonly List<object> _checks = new List<object>();
        private int _passed;
        private int _failed;

        private void Check(string name, bool ok, string detail = "")
        {
            if (ok) _passed++; else _failed++;
            _checks.Add(new { name, ok, detail });
        }

        private void Update()
        {
            if (_done) return;
            _frames++;
            var gc = GameController.instance;
            if ((gc == null || gc.terrainObjectAttrDic == null || gc.terrainObjectAttrDic.Count == 0) && _frames < 240)
                return;

            _done = true;
            try
            {
                RunChecks();
                WriteReport(null);
            }
            catch (Exception ex)
            {
                WriteReport(ex.ToString());
            }
            Application.Quit();
        }

        private void RunChecks()
        {
            BountifulForageConfig.ResetToDefaults();

            // 1. Patch summary
            Check("Patches.AppliedAtLeast11", BountifulForagePlugin.AppliedPatchCount >= 11, $"applied={BountifulForagePlugin.AppliedPatchCount}");
            Check("Patches.ZeroFailures", BountifulForagePlugin.FailedPatchCount == 0, $"failed={BountifulForagePlugin.FailedPatchCount}");

            // 2. Live DB verification (all 6 target IDs exist in Patch 1.0.22+)
            var gc = GameController.instance;
            Check("GameDB.TerrainAttrsLoaded", gc != null && gc.terrainObjectAttrDic != null && gc.terrainObjectAttrDic.Count > 300,
                $"count={(gc?.terrainObjectAttrDic?.Count ?? 0)}");

            int[] expectedIds = { 0, 20, 21, 22, 23, 1000 };
            foreach (int id in expectedIds)
            {
                var attr = gc.GetTerrainObjectAttrById(id);
                Check($"GameDB.HasAttr_{id}", attr != null && attr.outputItemList != null && attr.outputItemList.Count > 0,
                    attr != null ? $"en={attr.englishName}, outCount={attr.outputItemList?.Count}" : "missing");
            }

            // 3. Classification checks
            Check("Classify.Bush", BountifulForageRules.Classify(0) == ForageCategory.RegularBush);
            Check("Classify.Ramie", BountifulForageRules.Classify(20) == ForageCategory.WildHerb);
            Check("Classify.Cranberry", BountifulForageRules.Classify(21) == ForageCategory.BerryBush);
            Check("Classify.Blueberry", BountifulForageRules.Classify(22) == ForageCategory.BerryBush);
            Check("Classify.Prunella", BountifulForageRules.Classify(23) == ForageCategory.WildHerb);
            Check("Classify.RadiantFruitById", BountifulForageRules.Classify(1000) == ForageCategory.ProtectedRadiantFruit);
            Check("Classify.RadiantFruitByItem", BountifulForageRules.Classify(21, new[] { 208 }) == ForageCategory.ProtectedRadiantFruit);
            Check("Classify.TreeIgnored", BountifulForageRules.Classify(1) == ForageCategory.None);
            Check("Classify.CoconutTreeIgnored", BountifulForageRules.Classify(90) == ForageCategory.None);
            Check("Classify.FridgeIgnored", BountifulForageRules.Classify(37) == ForageCategory.None);

            // 4. Hard Radiant Fruit protection under extreme settings
            BountifulForageConfig.ApplyPreset(10, 20);
            var radiantRoll = BountifulForageRules.BuildRolledItemIds(1000, new[] { 208 }, false, out var radCat, out var radCounts);
            Check("RadiantFruit.NeverModifiedByAttrId", radiantRoll == null && radCat == ForageCategory.ProtectedRadiantFruit && radCounts[208] == 1);
            var radiantRoll2 = BountifulForageRules.BuildRolledItemIds(22, new[] { 208 }, false, out var radCat2, out var radCounts2);
            Check("RadiantFruit.NeverModifiedByItemId", radiantRoll2 == null && radCat2 == ForageCategory.ProtectedRadiantFruit);

            // 5. Default 3..7 inclusive distribution across 1000 rolls
            BountifulForageConfig.ResetToDefaults();
            int minSeen = 999, maxSeen = -1;
            bool outOfBounds = false;
            var detRng = new System.Random(42);
            for (int i = 0; i < 1000; i++)
            {
                var rolled = BountifulForageRules.BuildRolledItemIds(22, new[] { 202 }, false, out var cat, out var cnts, (a, b) => detRng.Next(a, b));
                if (rolled == null || cat != ForageCategory.BerryBush || !rolled.All(x => x == 202))
                {
                    outOfBounds = true;
                    break;
                }
                int c = rolled.Count;
                if (c < 3 || c > 7) outOfBounds = true;
                if (c < minSeen) minSeen = c;
                if (c > maxSeen) maxSeen = c;
            }
            Check("Distribution.Berries3To7Inclusive", !outOfBounds && minSeen == 3 && maxSeen == 7, $"min={minSeen}, max={maxSeen}");

            // 6. Bush independent rolls per resource (0, 20, 23)
            var bushOrig = new[] { 0, 0, 20, 20, 23, 23 };
            bool bushOk = true;
            bool sawDifferentPerResource = false;
            for (int i = 0; i < 100; i++)
            {
                var rolled = BountifulForageRules.BuildRolledItemIds(0, bushOrig, false, out var cat, out var cnts, (a, b) => detRng.Next(a, b));
                if (rolled == null || cat != ForageCategory.RegularBush) { bushOk = false; break; }
                int w = cnts[0], t = cnts[20], f = cnts[23];
                if (w < 3 || w > 7 || t < 3 || t > 7 || f < 3 || f > 7 || rolled.Count != w + t + f) { bushOk = false; break; }
                if (w != t || t != f) sawDifferentPerResource = true;
            }
            Check("Distribution.BushIndependentPerResource", bushOk && sawDifferentPerResource);

            // 7. Chopping toggle & master disable & category toggles
            BountifulForageConfig.ApplyToBushChopping.Value = false;
            Check("BushChop.OffReturnsNull", BountifulForageRules.BuildRolledItemIds(0, bushOrig, true, out _, out _) == null);
            Check("BushHand.StillWorksWhenChopOff", BountifulForageRules.BuildRolledItemIds(0, bushOrig, false, out _, out _) != null);
            BountifulForageConfig.ApplyToBushChopping.Value = true;
            Check("BushChop.OnRolls", BountifulForageRules.BuildRolledItemIds(0, bushOrig, true, out _, out _) != null);

            BountifulForageConfig.EnableBerries.Value = false;
            Check("Category.BerriesOffReturnsNull", BountifulForageRules.BuildRolledItemIds(21, new[] { 201 }, false, out _, out _) == null);
            BountifulForageConfig.EnableBerries.Value = true;

            BountifulForageConfig.Enabled.Value = false;
            Check("MasterToggle.OffReturnsNull", BountifulForageRules.BuildRolledItemIds(21, new[] { 201 }, false, out _, out _) == null);
            BountifulForageConfig.Enabled.Value = true;

            // 8. Range normalization & clamping
            var normSwap = BountifulForageRules.NormalizeRange(9, 4);
            Check("Range.NormalizeSwapped", normSwap.min == 4 && normSwap.max == 9);
            var normClamp = BountifulForageRules.NormalizeRange(-5, 999);
            Check("Range.ClampBounds", normClamp.min == 1 && normClamp.max == 30);

            // 9. Localization coverage RU / EN / ZH
            string[] keys = {
                "title", "enabled", "status_box", "last_forage", "last_none", "session_stats",
                "radiant_guard", "protected_tag", "presets", "preset_vanilla", "preset_modest",
                "preset_default", "preset_rich", "preset_generous", "cat_berries", "cat_herbs",
                "cat_bushes", "opt_bush_chop", "min_label", "max_label", "per_resource_hint",
                "reset", "close", "hotkey_hint", "unit_pcs", "obj_bush", "obj_ramie", "obj_cranberry",
                "obj_blueberry", "obj_prunella", "obj_radiant"
            };
            string savedLang = BountifulForageConfig.Language.Value;
            foreach (var lang in new[] { "ru", "en", "zh" })
            {
                BountifulForageConfig.Language.Value = lang;
                bool allOk = keys.All(k => !string.IsNullOrWhiteSpace(BountifulForageLocalization.T(k)) && BountifulForageLocalization.T(k) != k);
                Check($"I18n.{lang.ToUpperInvariant()}.AllKeysPresent", allOk);
            }
            BountifulForageConfig.Language.Value = savedLang;

            // 10. Reset defaults
            BountifulForageConfig.ApplyPreset(9, 14);
            BountifulForageConfig.ResetToDefaults();
            Check("Config.ResetRestores3To7",
                BountifulForageConfig.Enabled.Value &&
                BountifulForageConfig.BerriesMin.Value == 3 && BountifulForageConfig.BerriesMax.Value == 7 &&
                BountifulForageConfig.HerbsMin.Value == 3 && BountifulForageConfig.HerbsMax.Value == 7 &&
                BountifulForageConfig.BushMin.Value == 3 && BountifulForageConfig.BushMax.Value == 7);
        }

        private void WriteReport(string fatal)
        {
            var payload = new
            {
                phase = "headless",
                gameVersion = Application.version,
                passed = _passed,
                failed = _failed,
                fatal,
                checks = _checks
            };
            File.WriteAllText(TestHarnessPlugin.ReportPath, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    public class LiveWorldRunner : MonoBehaviour
    {
        public LiveWorldRunner(IntPtr ptr) : base(ptr) { }

        internal static bool WorldReady;
        private bool _loading;
        private bool _done;
        private float _worldReadyAt = -1f;
        private int _stage;
        private int _stageFrames;
        private readonly List<object> _checks = new List<object>();
        private int _passed;
        private int _failed;

        private void Check(string name, bool ok, string detail = "")
        {
            if (ok) _passed++; else _failed++;
            _checks.Add(new { name, ok, detail });
        }

        private static int CountItemEverywhere(HumanCharacterController player, int itemId)
        {
            int total = 0;

            if (player != null && player.characterData != null && player.characterData.Pointer != IntPtr.Zero)
            {
                try
                {
                    total += Mathf.RoundToInt(player.characterData.GetCarriedTotalItemNumberByID(itemId));
                }
                catch { }
            }

            // Also count ground items (in case player inventory was full and dropOnFail dropped items at feet)
            var igc = InGameController.instance;
            if (igc != null && igc.itemParent != null)
            {
                int childCount = igc.itemParent.childCount;
                for (int i = 0; i < childCount; i++)
                {
                    var ch = igc.itemParent.GetChild(i);
                    if (ch == null) continue;
                    var bi = ch.GetComponent<BasicItem>();
                    if (bi != null && bi.itemData != null && bi.itemData.itemId == itemId)
                        total += Mathf.Max(1, Mathf.RoundToInt(bi.itemData.itemNumberFloat));
                }
            }

            return total;
        }

        private void Update()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (_done) return;

            if (Time.realtimeSinceStartup > 120f)
            {
                Finish("Timeout waiting for live world");
                return;
            }

            try
            {
                if (!_loading)
                {
                    if (Time.realtimeSinceStartup < 4f || !GameController.initFinishFlag) return;
                    foreach (var p in new[] { GameConfigs.gameDataSavingPath, GameConfigs.mapDataSavingPath, GameConfigs.gameSettingsDataSavingPath })
                    {
                        if (!Path.GetFullPath(p).StartsWith(TestHarnessPlugin.Lab, StringComparison.OrdinalIgnoreCase))
                            throw new Exception("Unredirected save path: " + p);
                    }
                    var saveFile = Directory.GetFiles(Path.Combine(TestHarnessPlugin.Lab, "GameData", "GameData"), "*.game")
                        .OrderByDescending(File.GetLastWriteTimeUtc).First();
                    var data = GameDataManager.instance.LoadGameDataFromPath(saveFile);
                    if (data == null) throw new Exception("Failed to load copied save: " + saveFile);
                    _loading = true;
                    GameController.instance.gameData = data;
                    GameController.instance.LoadScene("Gaming");
                    return;
                }

                var gc = GameController.instance;
                var igc = InGameController.instance;
                if (gc == null || gc.Pointer == IntPtr.Zero || gc.playerCharacter == null || gc.playerCharacter.Pointer == IntPtr.Zero ||
                    igc == null || igc.Pointer == IntPtr.Zero)
                    return;

                WorldReady = true;
                Time.timeScale = 1f;
                if (_worldReadyAt < 0f)
                {
                    _worldReadyAt = Time.realtimeSinceStartup;
                    return;
                }
                if (Time.realtimeSinceStartup - _worldReadyAt < 3.5f)
                    return;
                if (!BountifulForageRuntimeGate.IsGameplayWorldReady() && Time.realtimeSinceStartup - _worldReadyAt < 45f)
                    return;

                var player = gc.playerCharacter;
                if (_stage == 0)
                {
                    RunLiveForageChecks(gc, player);
                    _stage = 10; // let 12-frame slide-in of SystemNotificationUI complete before capturing side-notification PNG
                    _stageFrames = 0;
                    return;
                }

                _stageFrames++;
                if (_stage == 10 && _stageFrames == 18)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(TestHarnessPlugin.ScreenshotDir, "notifications_ru.png"));
                    // Stage 1: render RU settings window with real telemetry populated!
                    BountifulForageConfig.ResetToDefaults();
                    BountifulForageConfig.Language.Value = "ru";
                    BountifulForageUI.SetMenuOpen(true);
                    _stage = 1;
                    _stageFrames = 0;
                    return;
                }
                if (_stage == 10)
                    return;

                if (_stage == 1 && _stageFrames == 6)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(TestHarnessPlugin.ScreenshotDir, "menu_ru.png"));
                    Check("LiveUI.MenuOpenRU", BountifulForageUI.IsMenuOpen && BountifulForageUI.LastUiErrorCount == 0,
                        $"rect={BountifulForageUI.CurrentWindowRect}, errors={BountifulForageUI.LastUiErrorCount}");
                    return;
                }
                if (_stage == 1 && _stageFrames == 9)
                {
                    BountifulForageConfig.Language.Value = "en";
                    _stage = 2;
                    _stageFrames = 0;
                    return;
                }

                if (_stage == 2 && _stageFrames == 6)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(TestHarnessPlugin.ScreenshotDir, "menu_en.png"));
                    Check("LiveUI.MenuOpenEN", BountifulForageUI.IsMenuOpen && BountifulForageUI.LastUiErrorCount == 0,
                        $"errors={BountifulForageUI.LastUiErrorCount}");
                    return;
                }
                if (_stage == 2 && _stageFrames == 9)
                {
                    BountifulForageConfig.Language.Value = "zh";
                    _stage = 3;
                    _stageFrames = 0;
                    return;
                }

                if (_stage == 3 && _stageFrames == 6)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(TestHarnessPlugin.ScreenshotDir, "menu_zh.png"));
                    Check("LiveUI.MenuOpenZH", BountifulForageUI.IsMenuOpen && BountifulForageUI.LastUiErrorCount == 0,
                        $"errors={BountifulForageUI.LastUiErrorCount}");
                    return;
                }
                if (_stage == 3 && _stageFrames == 9)
                {
                    BountifulForageUI.SetMenuOpen(false);
                    BountifulForageConfig.Language.Value = "auto";
                    BountifulForageConfig.ResetToDefaults();
                    Check("LiveUI.ClosedCleanly", !BountifulForageUI.IsMenuOpen && BountifulForageUI.LastUiErrorCount == 0);
                    _done = true;
                    Finish(null);
                }
            }
            catch (Exception ex)
            {
                _done = true;
                Finish(ex.ToString());
            }
        }

        private static bool TryGetSideNotice(int itemId, out int repeatCount, out string text)
        {
            repeatCount = 0;
            text = null;
            var itemAttr = ItemManager.instance != null ? ItemManager.instance.GetItemAttrById(itemId) : null;
            string itemName = itemAttr != null ? itemAttr.ItemName : null;
            var panel = SystemNotificationPanel._instance;
            if (panel == null || panel.Pointer == IntPtr.Zero || panel.activeNotifications == null || string.IsNullOrEmpty(itemName))
                return false;

            foreach (var kv in panel.activeNotifications)
            {
                var ui = kv.Value;
                if (ui == null || ui.Pointer == IntPtr.Zero) continue;
                string key = kv.Key ?? "";
                if (key.IndexOf(itemName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    repeatCount = ui.repeatCount;
                    text = ui.text != null ? ui.text.text : key;
                    return true;
                }
            }
            return false;
        }

        private void RunLiveForageChecks(GameController gc, HumanCharacterController player)
        {
            string gateReason = BountifulForageRuntimeGate.GetNotReadyReason();
            Check("Live.RuntimeGateReady", gateReason == null, gateReason ?? "ok");
            Check("Live.PatchesZeroFailures", BountifulForagePlugin.AppliedPatchCount >= 11 && BountifulForagePlugin.FailedPatchCount == 0,
                $"applied={BountifulForagePlugin.AppliedPatchCount}, failed={BountifulForagePlugin.FailedPatchCount}");

            BountifulForageRules.ResetTelemetry();
            BountifulForageConfig.ResetToDefaults();

            var plantPrefabs = Resources.LoadAll<TerrainObject_Plant>("");
            var colPrefabs = Resources.LoadAll<TerrainObject_Collectible>("");
            TerrainObject_Plant FindPlantPrefab(int id) => plantPrefabs?.FirstOrDefault(p => p != null && p.gameObject.name == id.ToString());
            TerrainObject_Collectible FindColPrefab(int id) => colPrefabs?.FirstOrDefault(p => p != null && p.gameObject.name == id.ToString());

            // Helper to spawn a detached test instance at player pos with real TerrainObjectAttr & ChunkData
            ChunkData chunk = null;
            try
            {
                if (MapController.instance != null && MapController.instance.currentChunkList != null && MapController.instance.currentChunkList.Count > 0)
                    chunk = MapController.instance.currentChunkList[0].chunkData;
            }
            catch { }

            // --- 1. Cranberry (ID 21) via real TerrainObject_Plant.PickPlant (exact 5) + side notification check ---
            {
                var prefab = FindPlantPrefab(21);
                var attr = gc.GetTerrainObjectAttrById(21);
                int origListCount = attr.outputItemList.Count;
                BountifulForageConfig.BerriesMin.Value = 5;
                BountifulForageConfig.BerriesMax.Value = 5;
                int before = CountItemEverywhere(player, 201);
                int infoBefore = InformationMassagePanel._instance != null && InformationMassagePanel._instance.historyLines != null
                    ? InformationMassagePanel._instance.historyLines.Count : 0;
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int after = CountItemEverywhere(player, 201);
                int gained = after - before;
                Check("Live.CranberryExact5", gained == 5 && attr.outputItemList.Count == origListCount,
                    $"gained={gained}, attrListRestored={attr.outputItemList.Count}/{origListCount}");

                bool foundNotice = TryGetSideNotice(201, out int rep5, out string txt5);
                Check("Live.CranberrySideNoticeExact5", foundNotice && rep5 == 5 && !string.IsNullOrEmpty(txt5) && txt5.EndsWith("5"),
                    $"found={foundNotice}, repeat={rep5}, text='{txt5}'");

                var infoPanel = InformationMassagePanel._instance;
                if (infoPanel != null && infoPanel.historyLines != null && infoPanel.historyLines.Count > infoBefore)
                {
                    int deltaLines = infoPanel.historyLines.Count - infoBefore;
                    string lastLine = infoPanel.historyLines[infoPanel.historyLines.Count - 1];
                    Check("Live.CranberryInfoLogSummarized", deltaLines <= 2 && !string.IsNullOrEmpty(lastLine) && lastLine.EndsWith("5"),
                        $"deltaLines={deltaLines}, lastLine='{lastLine}'");
                }
            }

            // --- 1b. Second Cranberry (ID 21) right after (exact 3) -> cumulative side notification 5 + 3 = 8 ---
            {
                var prefab = FindPlantPrefab(21);
                var attr = gc.GetTerrainObjectAttrById(21);
                BountifulForageConfig.BerriesMin.Value = 3;
                BountifulForageConfig.BerriesMax.Value = 3;
                int before = CountItemEverywhere(player, 201);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int gained = CountItemEverywhere(player, 201) - before;
                bool foundNotice = TryGetSideNotice(201, out int rep8, out string txt8);
                Check("Live.CranberryCumulativeSideNotice8", gained == 3 && foundNotice && rep8 == 8 && !string.IsNullOrEmpty(txt8) && txt8.EndsWith("8"),
                    $"gained={gained}, repeat={rep8}, text='{txt8}'");
            }

            // --- 2. Blueberry (ID 22) via real PickPlant with default 3..7 ---
            {
                BountifulForageConfig.ResetToDefaults();
                var prefab = FindPlantPrefab(22);
                var attr = gc.GetTerrainObjectAttrById(22);
                int origListCount = attr.outputItemList.Count;
                int before = CountItemEverywhere(player, 202);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int after = CountItemEverywhere(player, 202);
                int gained = after - before;
                Check("Live.BlueberryDefault3To7", gained >= 3 && gained <= 7 && attr.outputItemList.Count == origListCount,
                    $"gained={gained}, attrListRestored={attr.outputItemList.Count}/{origListCount}");
            }

            // --- 3. Prunella (ID 23) via real PickPlant with 4..6 ---
            {
                BountifulForageConfig.HerbsMin.Value = 4;
                BountifulForageConfig.HerbsMax.Value = 6;
                var prefab = FindPlantPrefab(23);
                var attr = gc.GetTerrainObjectAttrById(23);
                int origListCount = attr.outputItemList.Count;
                int before = CountItemEverywhere(player, 203);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int after = CountItemEverywhere(player, 203);
                int gained = after - before;
                Check("Live.Prunella4To6", gained >= 4 && gained <= 6 && attr.outputItemList.Count == origListCount,
                    $"gained={gained}, attrListRestored={attr.outputItemList.Count}/{origListCount}");
            }

            // --- 4. Ramie (ID 20) via real PickPlant with 6..6 (vanilla is 4) ---
            {
                BountifulForageConfig.HerbsMin.Value = 6;
                BountifulForageConfig.HerbsMax.Value = 6;
                var prefab = FindPlantPrefab(20);
                var attr = gc.GetTerrainObjectAttrById(20);
                int origListCount = attr.outputItemList.Count;
                int before = CountItemEverywhere(player, 23);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int after = CountItemEverywhere(player, 23);
                int gained = after - before;
                Check("Live.RamieExact6", gained == 6 && attr.outputItemList.Count == origListCount,
                    $"gained={gained}, attrListRestored={attr.outputItemList.Count}/{origListCount}");
            }

            // --- 5. RADIANT FRUIT (ID 1000) HARD PROTECTION under extreme 12..20 config ---
            {
                BountifulForageConfig.ApplyPreset(12, 20);
                var prefab = FindPlantPrefab(1000);
                var attr = gc.GetTerrainObjectAttrById(1000);
                int origListCount = attr.outputItemList.Count;
                int before = CountItemEverywhere(player, 208);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                int after = CountItemEverywhere(player, 208);
                int gained = after - before;
                bool foundRad = TryGetSideNotice(208, out int repRad, out string txtRad);
                Check("Live.RadiantFruitStrictlyOne", gained == 1 && attr.outputItemList.Count == 1 && BountifulForageRules.ProtectedRadiantSkips >= 1
                    && foundRad && repRad == 1,
                    $"gained={gained}, origListCount={origListCount}, protectedSkips={BountifulForageRules.ProtectedRadiantSkips}, sideRepeat={repRad}, text='{txtRad}'");
            }

            // --- 6. Bush (ID 0) hand-collect via real TerrainObject_Collectible.OnCollectActionFinish ---
            {
                BountifulForageConfig.ResetToDefaults();
                BountifulForageConfig.BushMin.Value = 4;
                BountifulForageConfig.BushMax.Value = 4;
                var prefab = FindColPrefab(0);
                var attr = gc.GetTerrainObjectAttrById(0);
                int origListCount = attr.outputItemList.Count;
                int w0 = CountItemEverywhere(player, 0);
                int t0 = CountItemEverywhere(player, 20);
                int f0 = CountItemEverywhere(player, 23);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.objectData = new TerrainObjectData { objectAttrId = 0 };
                inst.OnCollectActionFinish();
                int dw = CountItemEverywhere(player, 0) - w0;
                int dt = CountItemEverywhere(player, 20) - t0;
                int df = CountItemEverywhere(player, 23) - f0;
                Check("Live.BushCollectExact4Each", dw == 4 && dt == 4 && df == 4 && attr.outputItemList.Count == origListCount,
                    $"wood=+{dw}, twig=+{dt}, fibre=+{df}, attrListRestored={attr.outputItemList.Count}/{origListCount}");

                bool fw = TryGetSideNotice(0, out int rw, out string tw);
                bool ft = TryGetSideNotice(20, out int rt, out string tt);
                bool ff = TryGetSideNotice(23, out int rf, out string tf);
                // Fibre already received 6 from Ramie above, so cumulative Fibre side toast must be 6 + 4 = 10!
                Check("Live.BushSideNoticesExactCounts", fw && rw == 4 && ft && rt == 4 && ff && rf == 10,
                    $"wood=({rw}:'{tw}'), twig=({rt}:'{tt}'), fibre=({rf}:'{tf}')");
            }

            // --- 7. Bush (ID 0) chopping via real GenerateDestroyedItems (On vs Off) ---
            {
                var prefab = FindColPrefab(0);
                var attr = gc.GetTerrainObjectAttrById(0);
                int origListCount = attr.outputItemList.Count;

                // On (5..5)
                BountifulForageConfig.BushMin.Value = 5;
                BountifulForageConfig.BushMax.Value = 5;
                BountifulForageConfig.ApplyToBushChopping.Value = true;
                int w0 = CountItemEverywhere(player, 0);
                int t0 = CountItemEverywhere(player, 20);
                int f0 = CountItemEverywhere(player, 23);
                var inst1 = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst1.attr = attr;
                inst1.objectData = new TerrainObjectData { objectAttrId = 0 };
                inst1.GenerateDestroyedItems(Vector2.zero, 0);
                int dw1 = CountItemEverywhere(player, 0) - w0;
                int dt1 = CountItemEverywhere(player, 20) - t0;
                int df1 = CountItemEverywhere(player, 23) - f0;
                UnityEngine.Object.Destroy(inst1.gameObject);
                Check("Live.BushChopOnExact5Each", dw1 == 5 && dt1 == 5 && df1 == 5 && attr.outputItemList.Count == origListCount,
                    $"wood=+{dw1}, twig=+{dt1}, fibre=+{df1}");

                // Off -> vanilla 2 each
                BountifulForageConfig.ApplyToBushChopping.Value = false;
                w0 = CountItemEverywhere(player, 0);
                t0 = CountItemEverywhere(player, 20);
                f0 = CountItemEverywhere(player, 23);
                var inst2 = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst2.attr = attr;
                inst2.objectData = new TerrainObjectData { objectAttrId = 0 };
                inst2.GenerateDestroyedItems(Vector2.zero, 0);
                int dw2 = CountItemEverywhere(player, 0) - w0;
                int dt2 = CountItemEverywhere(player, 20) - t0;
                int df2 = CountItemEverywhere(player, 23) - f0;
                UnityEngine.Object.Destroy(inst2.gameObject);
                Check("Live.BushChopOffVanilla2Each", dw2 == 2 && dt2 == 2 && df2 == 2 && attr.outputItemList.Count == origListCount,
                    $"wood=+{dw2}, twig=+{dt2}, fibre=+{df2}");
            }

            // --- 8. Leave final real harvest on Blueberry 3..7 so UI telemetry shows a realistic berry harvest ---
            {
                BountifulForageConfig.ResetToDefaults();
                var prefab = FindPlantPrefab(22);
                var attr = gc.GetTerrainObjectAttrById(22);
                var inst = UnityEngine.Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
                inst.attr = attr;
                inst.currentChunkData = chunk;
                inst.PickPlant(null);
                Check("Live.TelemetryPopulated", BountifulForageRules.TotalForageEvents >= 7 && BountifulForageRules.LastRecord != null,
                    $"events={BountifulForageRules.TotalForageEvents}, lastAttr={BountifulForageRules.LastRecord?.AttrId}, lastTotal={BountifulForageRules.LastRecord?.TotalItems}");
            }
        }

        private void Finish(string fatal)
        {
            var payload = new
            {
                phase = "live-world",
                gameVersion = Application.version,
                passed = _passed,
                failed = _failed,
                fatal,
                checks = _checks
            };
            File.WriteAllText(TestHarnessPlugin.LiveReportPath, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
            Application.Quit();
        }
    }
}
