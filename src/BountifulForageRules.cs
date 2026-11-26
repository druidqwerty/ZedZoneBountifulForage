using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace ZedZone.BountifulForage
{
    public enum ForageCategory
    {
        None = 0,
        ProtectedRadiantFruit = 1,
        BerryBush = 2,
        WildHerb = 3,
        RegularBush = 4
    }

    public sealed class ForageRollRecord
    {
        public int AttrId;
        public ForageCategory Category;
        public bool Modified;
        public int TotalItems;
        public string SourceTag;
        public Dictionary<int, int> ItemCounts;
    }

    public static class BountifulForageRules
    {
        // Verified ZED ZONE TerrainObjectAttr IDs (Patch 1.0.22):
        public const int AttrIdBush = 0;
        public const int AttrIdRamie = 20;
        public const int AttrIdCranberry = 21;
        public const int AttrIdBlueberry = 22;
        public const int AttrIdPrunella = 23;
        public const int AttrIdRadiantFruit = 1000;

        // Verified ZED ZONE ItemAttr IDs:
        public const int ItemIdWood = 0;
        public const int ItemIdTwig = 20;
        public const int ItemIdPlantFibre = 23;
        public const int ItemIdCranberries = 201;
        public const int ItemIdBlueberry = 202;
        public const int ItemIdPrunella = 203;
        public const int ItemIdRadiantFruit = 208;

        public const int MinYieldLimit = 1;
        public const int MaxYieldLimit = 30;

        private static readonly System.Random FallbackRng = new System.Random();

        public static int TotalForageEvents { get; private set; }
        public static int ModifiedForageEvents { get; private set; }
        public static int ProtectedRadiantSkips { get; private set; }
        public static ForageRollRecord LastRecord { get; private set; }

        public static void ResetTelemetry()
        {
            TotalForageEvents = 0;
            ModifiedForageEvents = 0;
            ProtectedRadiantSkips = 0;
            LastRecord = null;
        }

        public static bool IsAliveUnity(UnityEngine.Object obj)
        {
            return !ReferenceEquals(obj, null) && obj.Pointer != IntPtr.Zero && obj != null;
        }

        public static bool IsAliveIl2Cpp(Il2CppObjectBase obj)
        {
            return !ReferenceEquals(obj, null) && obj.Pointer != IntPtr.Zero;
        }

        public static int ClampCount(int value)
        {
            if (value < MinYieldLimit) return MinYieldLimit;
            if (value > MaxYieldLimit) return MaxYieldLimit;
            return value;
        }

        public static (int min, int max) NormalizeRange(int min, int max)
        {
            int a = ClampCount(min);
            int b = ClampCount(max);
            return a <= b ? (a, b) : (b, a);
        }

        public static bool IsProtectedRadiantFruit(int attrId, IList<int> outputItemIds)
        {
            if (attrId == AttrIdRadiantFruit)
                return true;
            if (outputItemIds != null)
            {
                for (int i = 0; i < outputItemIds.Count; i++)
                {
                    if (outputItemIds[i] == ItemIdRadiantFruit)
                        return true;
                }
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsProtectedRadiantFruit(TerrainObjectAttr attr)
        {
            if (!IsAliveIl2Cpp(attr)) return false;
            if (attr.id == AttrIdRadiantFruit) return true;
            var list = attr.outputItemList;
            if (IsAliveIl2Cpp(list))
            {
                int count = list.Count;
                for (int i = 0; i < count; i++)
                {
                    if (list[i] == ItemIdRadiantFruit)
                        return true;
                }
            }
            return false;
        }

        public static ForageCategory Classify(int attrId, IList<int> outputItemIds = null)
        {
            if (IsProtectedRadiantFruit(attrId, outputItemIds))
                return ForageCategory.ProtectedRadiantFruit;

            switch (attrId)
            {
                case AttrIdCranberry:
                case AttrIdBlueberry:
                    return ForageCategory.BerryBush;
                case AttrIdRamie:
                case AttrIdPrunella:
                    return ForageCategory.WildHerb;
                case AttrIdBush:
                    return ForageCategory.RegularBush;
                default:
                    return ForageCategory.None;
            }
        }

        public static bool TryGetConfiguredRange(ForageCategory category, bool isChopping, out int min, out int max)
        {
            min = 1;
            max = 1;

            if (BountifulForageConfig.Enabled == null || !BountifulForageConfig.Enabled.Value)
                return false;

            switch (category)
            {
                case ForageCategory.BerryBush:
                    if (BountifulForageConfig.EnableBerries == null || !BountifulForageConfig.EnableBerries.Value)
                        return false;
                    (min, max) = NormalizeRange(
                        BountifulForageConfig.BerriesMin?.Value ?? BountifulForageConfig.DefaultMin,
                        BountifulForageConfig.BerriesMax?.Value ?? BountifulForageConfig.DefaultMax);
                    return true;

                case ForageCategory.WildHerb:
                    if (BountifulForageConfig.EnableHerbs == null || !BountifulForageConfig.EnableHerbs.Value)
                        return false;
                    (min, max) = NormalizeRange(
                        BountifulForageConfig.HerbsMin?.Value ?? BountifulForageConfig.DefaultMin,
                        BountifulForageConfig.HerbsMax?.Value ?? BountifulForageConfig.DefaultMax);
                    return true;

                case ForageCategory.RegularBush:
                    if (BountifulForageConfig.EnableBushes == null || !BountifulForageConfig.EnableBushes.Value)
                        return false;
                    if (isChopping && (BountifulForageConfig.ApplyToBushChopping == null || !BountifulForageConfig.ApplyToBushChopping.Value))
                        return false;
                    (min, max) = NormalizeRange(
                        BountifulForageConfig.BushMin?.Value ?? BountifulForageConfig.DefaultMin,
                        BountifulForageConfig.BushMax?.Value ?? BountifulForageConfig.DefaultMax);
                    return true;

                case ForageCategory.ProtectedRadiantFruit:
                default:
                    return false;
            }
        }

        public static int RollInclusive(int min, int max, Func<int, int, int> rng = null)
        {
            var (lo, hi) = NormalizeRange(min, max);
            if (lo == hi) return lo;
            if (rng != null)
            {
                int val = rng(lo, hi + 1);
                if (val < lo) val = lo;
                if (val > hi) val = hi;
                return val;
            }

            try
            {
                return UnityEngine.Random.Range(lo, hi + 1);
            }
            catch
            {
                lock (FallbackRng)
                {
                    return FallbackRng.Next(lo, hi + 1);
                }
            }
        }

        /// <summary>
        /// Builds the rolled item ID list for a forageable terrain object.
        /// Preserves unique item types from the original output list and rolls an independent
        /// count in [min, max] for each unique item type.
        /// Never modifies Radiant Fruit (attrId 1000 or itemId 208).
        /// </summary>
        public static List<int> BuildRolledItemIds(
            int attrId,
            IList<int> originalOutputIds,
            bool isChopping,
            out ForageCategory category,
            out Dictionary<int, int> countsByItem,
            Func<int, int, int> rng = null)
        {
            countsByItem = new Dictionary<int, int>();
            category = Classify(attrId, originalOutputIds);

            if (originalOutputIds == null || originalOutputIds.Count == 0)
                return null;

            if (category == ForageCategory.ProtectedRadiantFruit)
            {
                for (int i = 0; i < originalOutputIds.Count; i++)
                {
                    int id = originalOutputIds[i];
                    countsByItem[id] = countsByItem.TryGetValue(id, out int cur) ? cur + 1 : 1;
                }
                return null;
            }

            if (!TryGetConfiguredRange(category, isChopping, out int min, out int max))
            {
                for (int i = 0; i < originalOutputIds.Count; i++)
                {
                    int id = originalOutputIds[i];
                    countsByItem[id] = countsByItem.TryGetValue(id, out int cur) ? cur + 1 : 1;
                }
                return null;
            }

            // Collect distinct item IDs in original order (defensively excluding Radiant Fruit item ID 208).
            var uniqueIds = new List<int>(4);
            for (int i = 0; i < originalOutputIds.Count; i++)
            {
                int iid = originalOutputIds[i];
                if (iid == ItemIdRadiantFruit)
                    return null;
                if (!uniqueIds.Contains(iid))
                    uniqueIds.Add(iid);
            }

            if (uniqueIds.Count == 0)
                return null;

            var rolled = new List<int>(uniqueIds.Count * max);
            for (int u = 0; u < uniqueIds.Count; u++)
            {
                int iid = uniqueIds[u];
                int qty = RollInclusive(min, max, rng);
                countsByItem[iid] = qty;
                for (int k = 0; k < qty; k++)
                    rolled.Add(iid);
            }

            return rolled;
        }

        public static void RecordEvent(int attrId, ForageCategory category, bool modified, Dictionary<int, int> itemCounts, string sourceTag)
        {
            if (category == ForageCategory.None) return;

            TotalForageEvents++;
            if (category == ForageCategory.ProtectedRadiantFruit)
                ProtectedRadiantSkips++;
            else if (modified)
                ModifiedForageEvents++;

            int total = 0;
            if (itemCounts != null)
            {
                foreach (var kv in itemCounts)
                    total += kv.Value;
            }

            LastRecord = new ForageRollRecord
            {
                AttrId = attrId,
                Category = category,
                Modified = modified,
                TotalItems = total,
                SourceTag = sourceTag ?? "",
                ItemCounts = itemCounts != null ? new Dictionary<int, int>(itemCounts) : new Dictionary<int, int>()
            };
        }
    }
}
