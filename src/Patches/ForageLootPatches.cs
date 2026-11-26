using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace ZedZone.BountifulForage.Patches
{
    public sealed class OutputListSwapState
    {
        public TerrainObjectAttr Attr;
        public Il2CppSystem.Collections.Generic.List<int> OriginalList;
        public ForageNotificationBatch NotificationBatch;
    }

    internal static class ForageSwapHelper
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static OutputListSwapState TryBeginSwap(
            TerrainObjectAttr attr,
            bool isChopping,
            string sourceTag,
            bool trackNotifications)
        {
            if (!BountifulForageRules.IsAliveIl2Cpp(attr))
                return null;

            var origList = attr.outputItemList;
            if (!BountifulForageRules.IsAliveIl2Cpp(origList))
                return null;

            int origCount = origList.Count;
            if (origCount <= 0)
                return null;

            int attrId = attr.id;

            // Fast exit for unrelated terrain objects (trees, furniture, rocks, walls, etc.)
            var preCat = BountifulForageRules.Classify(attrId);
            if (preCat == ForageCategory.None)
                return null;

            var managedOrig = new List<int>(origCount);
            for (int i = 0; i < origCount; i++)
                managedOrig.Add(origList[i]);

            var rolled = BountifulForageRules.BuildRolledItemIds(
                attrId,
                managedOrig,
                isChopping,
                out ForageCategory category,
                out Dictionary<int, int> countsByItem);

            if (category == ForageCategory.ProtectedRadiantFruit)
            {
                // Hard invariant: Radiant Fruit (ID 1000 / Item 208) is NEVER modified.
                BountifulForageRules.RecordEvent(attrId, category, false, countsByItem, sourceTag);
                return null;
            }

            if (rolled == null || rolled.Count == 0)
            {
                BountifulForageRules.RecordEvent(attrId, category, false, countsByItem, sourceTag);
                return null;
            }

            var tempList = new Il2CppSystem.Collections.Generic.List<int>(rolled.Count);
            for (int i = 0; i < rolled.Count; i++)
                tempList.Add(rolled[i]);

            attr.outputItemList = tempList;
            BountifulForageRules.RecordEvent(attrId, category, true, countsByItem, sourceTag);

            return new OutputListSwapState
            {
                Attr = attr,
                OriginalList = origList,
                NotificationBatch = trackNotifications ? ForageNotificationTracker.BeginScope() : null
            };
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void EndSwap(OutputListSwapState state)
        {
            if (state == null) return;
            try
            {
                if (BountifulForageRules.IsAliveIl2Cpp(state.Attr))
                {
                    state.Attr.outputItemList = state.OriginalList;
                }
            }
            finally
            {
                if (state.NotificationBatch != null)
                {
                    ForageNotificationTracker.EndScopeAndFlush(state.NotificationBatch);
                    state.NotificationBatch = null;
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static TerrainObjectAttr ResolveDestroyAttr(TerrainObject obj)
        {
            if (!BountifulForageRules.IsAliveUnity(obj)) return null;

            // Match TerrainObject.GenerateDestroyedItems native lookup:
            // GameController.instance.GetTerrainObjectAttrById(this.objectData.objectAttrId)
            var data = obj.objectData;
            var gc = GameController.instance;
            if (BountifulForageRules.IsAliveIl2Cpp(data) && BountifulForageRules.IsAliveUnity(gc))
            {
                var lookedUp = gc.GetTerrainObjectAttrById(data.objectAttrId);
                if (BountifulForageRules.IsAliveIl2Cpp(lookedUp))
                    return lookedUp;
            }

            return BountifulForageRules.IsAliveIl2Cpp(obj.attr) ? obj.attr : null;
        }
    }

    /// <summary>
    /// Handles wild plants picked via E / interact:
    /// Cranberry (21), Blueberry (22), Prunella (23), Ramie (20).
    /// Strictly protects Radiant Fruit (1000 / item 208).
    /// </summary>
    [HarmonyPatch(typeof(TerrainObject_Plant), "PickPlant")]
    public static class Patch_TerrainObject_Plant_PickPlant
    {
        public static void Prefix(TerrainObject_Plant __instance, out OutputListSwapState __state)
        {
            __state = null;
            try
            {
                if (!BountifulForageRules.IsAliveUnity(__instance)) return;
                // Guard against MSVC /OPT:ICF merging across sibling types.
                var plant = __instance.TryCast<TerrainObject_Plant>();
                if (!BountifulForageRules.IsAliveUnity(plant)) return;

                __state = ForageSwapHelper.TryBeginSwap(plant.attr, isChopping: false, sourceTag: "PickPlant", trackNotifications: true);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("PickPlant.Prefix", ex);
            }
        }

        public static Exception Finalizer(OutputListSwapState __state, Exception __exception)
        {
            try
            {
                ForageSwapHelper.EndSwap(__state);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("PickPlant.Finalizer", ex);
            }
            return __exception;
        }
    }

    /// <summary>
    /// Handles hand-collected TerrainObject_Collectible objects:
    /// Bush (ID 0: Wood, Twig, Plant Fibre).
    /// </summary>
    [HarmonyPatch(typeof(TerrainObject_Collectible), "OnCollectActionFinish")]
    public static class Patch_TerrainObject_Collectible_OnCollectActionFinish
    {
        public static void Prefix(TerrainObject_Collectible __instance, out OutputListSwapState __state)
        {
            __state = null;
            try
            {
                if (!BountifulForageRules.IsAliveUnity(__instance)) return;
                var collectible = __instance.TryCast<TerrainObject_Collectible>();
                if (!BountifulForageRules.IsAliveUnity(collectible)) return;

                __state = ForageSwapHelper.TryBeginSwap(collectible.attr, isChopping: false, sourceTag: "CollectBush", trackNotifications: true);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("OnCollectActionFinish.Prefix", ex);
            }
        }

        public static Exception Finalizer(OutputListSwapState __state, Exception __exception)
        {
            try
            {
                ForageSwapHelper.EndSwap(__state);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("OnCollectActionFinish.Finalizer", ex);
            }
            return __exception;
        }
    }

    /// <summary>
    /// Handles chopping/destroying a Bush (ID 0) when ApplyToBushChopping is enabled.
    /// Does not touch trees, furniture, containers, rocks, or Radiant Fruit.
    /// </summary>
    [HarmonyPatch(typeof(TerrainObject), "GenerateDestroyedItems")]
    public static class Patch_TerrainObject_GenerateDestroyedItems
    {
        public static void Prefix(TerrainObject __instance, out OutputListSwapState __state)
        {
            __state = null;
            try
            {
                if (!BountifulForageRules.IsAliveUnity(__instance)) return;
                var attr = ForageSwapHelper.ResolveDestroyAttr(__instance);
                if (!BountifulForageRules.IsAliveIl2Cpp(attr)) return;

                // Only apply to Bush (ID 0) on destruction; leave trees and all other objects 100% vanilla.
                if (attr.id != BountifulForageRules.AttrIdBush)
                    return;

                __state = ForageSwapHelper.TryBeginSwap(attr, isChopping: true, sourceTag: "ChopBush", trackNotifications: false);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("GenerateDestroyedItems.Prefix", ex);
            }
        }

        public static Exception Finalizer(OutputListSwapState __state, Exception __exception)
        {
            try
            {
                ForageSwapHelper.EndSwap(__state);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("GenerateDestroyedItems.Finalizer", ex);
            }
            return __exception;
        }
    }
}
