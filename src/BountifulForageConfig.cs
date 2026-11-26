using System;
using BepInEx.Configuration;
using UnityEngine;

namespace ZedZone.BountifulForage
{
    public static class BountifulForageConfig
    {
        public const int DefaultMin = 3;
        public const int DefaultMax = 7;

        private static ConfigFile _config;

        public static ConfigEntry<bool> Enabled;

        public static ConfigEntry<bool> EnableBerries;
        public static ConfigEntry<int> BerriesMin;
        public static ConfigEntry<int> BerriesMax;

        public static ConfigEntry<bool> EnableHerbs;
        public static ConfigEntry<int> HerbsMin;
        public static ConfigEntry<int> HerbsMax;

        public static ConfigEntry<bool> EnableBushes;
        public static ConfigEntry<int> BushMin;
        public static ConfigEntry<int> BushMax;
        public static ConfigEntry<bool> ApplyToBushChopping;

        public static ConfigEntry<KeyCode> MenuHotkey;
        public static ConfigEntry<string> Language;
        public static ConfigEntry<float> WindowX;
        public static ConfigEntry<float> WindowY;

        public static void Bind(ConfigFile config)
        {
            _config = config;

            Enabled = config.Bind(
                "General",
                "Enabled",
                true,
                "Master toggle for Bountiful Forage. Radiant Fruit (ID 1000 / Item 208) is always protected and never modified.");

            EnableBerries = config.Bind(
                "Berries",
                "EnableBerries",
                true,
                "Adjust random harvest yield when picking wild berry bushes (Cranberry ID 21, Blueberry ID 22).");

            BerriesMin = config.Bind(
                "Berries",
                "BerriesMin",
                DefaultMin,
                new ConfigDescription(
                    "Minimum berries gained per wild berry bush (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            BerriesMax = config.Bind(
                "Berries",
                "BerriesMax",
                DefaultMax,
                new ConfigDescription(
                    "Maximum berries gained per wild berry bush (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            EnableHerbs = config.Bind(
                "Herbs",
                "EnableHerbs",
                true,
                "Adjust random harvest yield when picking wild herbs & fibre plants (Prunella ID 23, Ramie ID 20). Radiant Fruit (ID 1000) is strictly excluded.");

            HerbsMin = config.Bind(
                "Herbs",
                "HerbsMin",
                DefaultMin,
                new ConfigDescription(
                    "Minimum items gained per wild herb/ramie plant (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            HerbsMax = config.Bind(
                "Herbs",
                "HerbsMax",
                DefaultMax,
                new ConfigDescription(
                    "Maximum items gained per wild herb/ramie plant (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            EnableBushes = config.Bind(
                "Bushes",
                "EnableBushes",
                true,
                "Adjust random yield when collecting regular bushes (Bush ID 0: Wood, Twigs, Plant Fibre — rolled independently per resource).");

            BushMin = config.Bind(
                "Bushes",
                "BushMin",
                DefaultMin,
                new ConfigDescription(
                    "Minimum count per resource type (Wood, Twig, Plant Fibre) from a Bush (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            BushMax = config.Bind(
                "Bushes",
                "BushMax",
                DefaultMax,
                new ConfigDescription(
                    "Maximum count per resource type (Wood, Twig, Plant Fibre) from a Bush (inclusive, 1..30).",
                    new AcceptableValueRange<int>(BountifulForageRules.MinYieldLimit, BountifulForageRules.MaxYieldLimit)));

            ApplyToBushChopping = config.Bind(
                "Bushes",
                "ApplyToBushChopping",
                true,
                "Also apply the Bush Min..Max yield when chopping/destroying a Bush (ID 0) with weapons/tools instead of hand-collecting.");

            MenuHotkey = config.Bind(
                "UI",
                "MenuHotkey",
                KeyCode.F11,
                "Hotkey to open/close the Bountiful Forage settings window.");

            Language = config.Bind(
                "UI",
                "Language",
                "auto",
                new ConfigDescription(
                    "UI language: auto, en, ru, zh.",
                    new AcceptableValueList<string>("auto", "en", "ru", "zh")));

            WindowX = config.Bind(
                "UI",
                "WindowX",
                -1f,
                "Saved horizontal window position (-1 = auto center).");

            WindowY = config.Bind(
                "UI",
                "WindowY",
                -1f,
                "Saved vertical window position (-1 = auto center).");

            ClampAll();
        }

        public static void ClampAll()
        {
            ClampRange(BerriesMin, BerriesMax);
            ClampRange(HerbsMin, HerbsMax);
            ClampRange(BushMin, BushMax);
        }

        private static void ClampRange(ConfigEntry<int> minEntry, ConfigEntry<int> maxEntry)
        {
            if (minEntry == null || maxEntry == null) return;
            int mn = BountifulForageRules.ClampCount(minEntry.Value);
            int mx = BountifulForageRules.ClampCount(maxEntry.Value);
            if (mn > mx) mx = mn;
            minEntry.Value = mn;
            maxEntry.Value = mx;
        }

        public static void ApplyPreset(int min, int max)
        {
            int mn = BountifulForageRules.ClampCount(min);
            int mx = BountifulForageRules.ClampCount(max);
            if (mn > mx) mx = mn;

            if (BerriesMin != null) BerriesMin.Value = mn;
            if (BerriesMax != null) BerriesMax.Value = mx;
            if (HerbsMin != null) HerbsMin.Value = mn;
            if (HerbsMax != null) HerbsMax.Value = mx;
            if (BushMin != null) BushMin.Value = mn;
            if (BushMax != null) BushMax.Value = mx;
            SaveSafe();
        }

        public static void ResetToDefaults()
        {
            if (Enabled != null) Enabled.Value = true;
            if (EnableBerries != null) EnableBerries.Value = true;
            if (BerriesMin != null) BerriesMin.Value = DefaultMin;
            if (BerriesMax != null) BerriesMax.Value = DefaultMax;
            if (EnableHerbs != null) EnableHerbs.Value = true;
            if (HerbsMin != null) HerbsMin.Value = DefaultMin;
            if (HerbsMax != null) HerbsMax.Value = DefaultMax;
            if (EnableBushes != null) EnableBushes.Value = true;
            if (BushMin != null) BushMin.Value = DefaultMin;
            if (BushMax != null) BushMax.Value = DefaultMax;
            if (ApplyToBushChopping != null) ApplyToBushChopping.Value = true;
            SaveSafe();
        }

        public static void SaveSafe()
        {
            try
            {
                ClampAll();
                _config?.Save();
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("ConfigSave", ex);
            }
        }
    }
}
