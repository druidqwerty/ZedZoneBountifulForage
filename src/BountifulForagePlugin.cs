using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ZedZone.BountifulForage
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class BountifulForagePlugin : BasePlugin
    {
        public const string PluginGuid = "com.druid.zedzone.bountifulforage";
        public const string PluginName = "Bountiful Forage";
        public const string PluginVersion = "1.0.1";

        internal static ManualLogSource Logger;
        internal static Harmony HarmonyInstance;
        public static int AppliedPatchCount { get; private set; }
        public static int FailedPatchCount { get; private set; }

        private static readonly HashSet<string> LoggedErrors = new HashSet<string>();

        public override void Load()
        {
            Logger = Log;
            BountifulForageConfig.Bind(Config);

            HarmonyInstance = new Harmony(PluginGuid);
            AppliedPatchCount = SafeHarmonyPatcher.PatchAssemblySafely(
                HarmonyInstance,
                typeof(BountifulForagePlugin).Assembly,
                Logger,
                out int failed);
            FailedPatchCount = failed;

            AddComponent<BountifulForageUI>();

            Logger.LogInfo(
                $"[BountifulForage] v{PluginVersion} loaded (patches={AppliedPatchCount}, failed={FailedPatchCount}). " +
                $"Enabled={BountifulForageConfig.Enabled.Value}, " +
                $"Berries={BountifulForageConfig.EnableBerries.Value} ({BountifulForageConfig.BerriesMin.Value}-{BountifulForageConfig.BerriesMax.Value}), " +
                $"Herbs={BountifulForageConfig.EnableHerbs.Value} ({BountifulForageConfig.HerbsMin.Value}-{BountifulForageConfig.HerbsMax.Value}), " +
                $"Bushes={BountifulForageConfig.EnableBushes.Value} ({BountifulForageConfig.BushMin.Value}-{BountifulForageConfig.BushMax.Value}, Chop={BountifulForageConfig.ApplyToBushChopping.Value}), " +
                $"RadiantFruitProtected=ALWAYS(1), Hotkey={BountifulForageConfig.MenuHotkey.Value}");
        }

        internal static void LogOnce(string key, Exception ex)
        {
            if (LoggedErrors.Add(key))
            {
                Logger?.LogError($"[BountifulForage] Error in {key}: {ex}");
            }
        }
    }
}
