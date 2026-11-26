using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace ZedZone.BountifulForage
{
    public static class SafeHarmonyPatcher
    {
        public static int PatchAssemblySafely(Harmony harmony, Assembly assembly, ManualLogSource log, out int failedCount)
        {
            int applied = 0;
            failedCount = 0;
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            for (int i = 0; i < types.Length; i++)
            {
                var type = types[i];
                if (type == null) continue;
                var attrs = type.GetCustomAttributes(typeof(HarmonyPatch), false);
                if (attrs == null || attrs.Length == 0) continue;

                try
                {
                    var processor = harmony.CreateClassProcessor(type);
                    var methods = processor.Patch();
                    int count = methods != null ? methods.Count : 0;
                    applied += count;
                    log?.LogInfo($"[BountifulForage] Patched {type.Name} ({count} target(s)).");
                }
                catch (Exception ex)
                {
                    failedCount++;
                    log?.LogError($"[BountifulForage] Failed to patch {type.Name}: {ex}");
                }
            }

            log?.LogInfo($"[BountifulForage] Patch summary: applied={applied}, failed={failedCount}.");
            return applied;
        }
    }
}
