using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace ZedZone.BountifulForage.Patches
{
    public sealed class ForageNotificationBatch
    {
        internal sealed class ItemNotice
        {
            public string NotificationKey;
            public string RawMassageText;
            public int ExtraAddedCount;
        }

        internal readonly Dictionary<int, ItemNotice> Items = new Dictionary<int, ItemNotice>();
        internal readonly List<int> ItemOrder = new List<int>();
        internal readonly HashSet<int> FailedItems = new HashSet<int>();
        internal bool InvFullNotified;
        internal bool InvFullLogged;
        internal string InvFullKey;
        internal bool NeedsDeferredInvFullNotice;
    }

    public sealed class TryAddNotificationState
    {
        public ForageNotificationBatch Batch;
        public int ItemId;
        public bool IsFirstAttemptForItem;
        public bool SuppressedNativeNotice;
        public List<string> SavedTempSet;
        public int PreMassageCount;
    }

    /// <summary>
    /// Fixes ZED ZONE's same-frame SystemNotificationPanel.notificationTempSet suppression
    /// during multi-item forage harvests (PickPlant / OnCollectActionFinish), so the side
    /// pickup toast displays the real picked count (e.g. "×5") via native AddRepeat() with
    /// zero duplicate SFX spam and a single summarized InformationMassagePanel log line.
    /// </summary>
    internal static class ForageNotificationTracker
    {
        private const int TextIdInventoryFull = 2014; // 0x7DE verified in TryAddItemToCharacter (Patch 1.0.22)

        private static readonly Stack<ForageNotificationBatch> ScopeStack = new Stack<ForageNotificationBatch>();

        public static bool IsActive => ScopeStack.Count > 0;
        public static ForageNotificationBatch Current => ScopeStack.Count > 0 ? ScopeStack.Peek() : null;

        // Diagnostic counters for automated tests and verification
        public static int LastFlushedBatchItemTypes { get; private set; }
        public static int LastFlushedTotalExtraRepeats { get; private set; }
        public static string LastDetectedSeparator { get; private set; } = " ×";

        public static ForageNotificationBatch BeginScope()
        {
            var batch = new ForageNotificationBatch();
            ScopeStack.Push(batch);
            return batch;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void EndScopeAndFlush(ForageNotificationBatch expectedBatch)
        {
            if (expectedBatch == null) return;

            ForageNotificationBatch popped = null;
            try
            {
                if (ScopeStack.Count > 0 && ReferenceEquals(ScopeStack.Peek(), expectedBatch))
                {
                    popped = ScopeStack.Pop();
                }
                else
                {
                    // Defensive unwind in case of an unexpected nested mismatch.
                    while (ScopeStack.Count > 0)
                    {
                        var top = ScopeStack.Pop();
                        if (ReferenceEquals(top, expectedBatch))
                        {
                            popped = top;
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("ForageNotificationTracker.Pop", ex);
            }

            if (popped != null)
            {
                FlushBatch(popped);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void FlushBatch(ForageNotificationBatch batch)
        {
            try
            {
                var notifPanel = SystemNotificationPanel._instance;
                var infoPanel = InformationMassagePanel._instance;

                int typesUpdated = 0;
                int totalExtra = 0;

                for (int i = 0; i < batch.ItemOrder.Count; i++)
                {
                    int itemId = batch.ItemOrder[i];
                    if (!batch.Items.TryGetValue(itemId, out var notice) || notice == null)
                        continue;

                    if (notice.ExtraAddedCount <= 0)
                        continue;

                    typesUpdated++;
                    totalExtra += notice.ExtraAddedCount;

                    string sep = LastDetectedSeparator;

                    // 1. Update side pickup notification via ZED ZONE's native AddRepeat().
                    if (BountifulForageRules.IsAliveUnity(notifPanel)
                        && !string.IsNullOrEmpty(notice.NotificationKey)
                        && BountifulForageRules.IsAliveIl2Cpp(notifPanel.activeNotifications))
                    {
                        if (notifPanel.activeNotifications.TryGetValue(notice.NotificationKey, out SystemNotificationUI ui)
                            && BountifulForageRules.IsAliveUnity(ui)
                            && !ui.isExiting)
                        {
                            // Call #1 already accounted for +1. Add (ExtraAddedCount - 1) then invoke native AddRepeat() once
                            // so native text formatting, adaptive pill sizing, hold timer, and single highlight flash all run cleanly.
                            if (notice.ExtraAddedCount > 1)
                            {
                                ui.repeatCount += (notice.ExtraAddedCount - 1);
                            }
                            ui.AddRepeat();

                            string detected = TryExtractNativeSeparator(ui);
                            if (!string.IsNullOrEmpty(detected))
                            {
                                sep = detected;
                                LastDetectedSeparator = detected;
                            }
                        }
                    }

                    // 2. Summarize the single line appended to InformationMassagePanel so it shows the exact batch count.
                    if (BountifulForageRules.IsAliveUnity(infoPanel) && BountifulForageRules.IsAliveIl2Cpp(infoPanel.historyLines))
                    {
                        string target = !string.IsNullOrEmpty(notice.RawMassageText)
                            ? notice.RawMassageText
                            : notice.NotificationKey;

                        if (!string.IsNullOrEmpty(target))
                        {
                            int count = infoPanel.historyLines.Count;
                            int minIdx = Math.Max(0, count - 10);
                            for (int idx = count - 1; idx >= minIdx; idx--)
                            {
                                if (string.Equals(infoPanel.historyLines[idx], target, StringComparison.Ordinal))
                                {
                                    int batchTotal = 1 + notice.ExtraAddedCount;
                                    infoPanel.historyLines[idx] = target + sep + batchTotal;
                                    if (idx == count - 1)
                                    {
                                        infoPanel.lastMassage = infoPanel.historyLines[idx];
                                    }
                                    infoPanel.RefreshDisplay();
                                    break;
                                }
                            }
                        }
                    }
                }

                LastFlushedBatchItemTypes = typesUpdated;
                LastFlushedTotalExtraRepeats = totalExtra;

                // 3. Partial overflow case: item #1 succeeded, then inventory filled up on item #2..N.
                if (batch.NeedsDeferredInvFullNotice && !batch.InvFullNotified)
                {
                    EmitDeferredInventoryFullNotice(infoPanel);
                }
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("ForageNotificationTracker.FlushBatch", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string TryExtractNativeSeparator(SystemNotificationUI ui)
        {
            if (!BountifulForageRules.IsAliveUnity(ui) || !BountifulForageRules.IsAliveUnity(ui.text))
                return null;

            string full = ui.text.text;
            string baseStr = ui.baseStr;
            string countStr = ui.repeatCount.ToString();

            if (string.IsNullOrEmpty(full) || string.IsNullOrEmpty(baseStr))
                return null;

            if (full.StartsWith(baseStr, StringComparison.Ordinal)
                && full.EndsWith(countStr, StringComparison.Ordinal)
                && full.Length > baseStr.Length + countStr.Length)
            {
                return full.Substring(baseStr.Length, full.Length - baseStr.Length - countStr.Length);
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void EmitDeferredInventoryFullNotice(InformationMassagePanel infoPanel)
        {
            try
            {
                string fullMsg = null;
                var tm = TextManager.instance;
                if (BountifulForageRules.IsAliveIl2Cpp(tm))
                {
                    fullMsg = tm.GetText(TextIdInventoryFull);
                }
                if (string.IsNullOrEmpty(fullMsg))
                    return;

                if (BountifulForageRules.IsAliveUnity(infoPanel))
                {
                    infoPanel.ShowMassage(fullMsg, false);
                }
                SystemNotificationPanel.ShowNotificationSafe(fullMsg, true);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("ForageNotificationTracker.EmitDeferredInvFull", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static List<string> SnapshotAndClearTempSet(SystemNotificationPanel panel, string keepKey)
        {
            if (!BountifulForageRules.IsAliveUnity(panel)) return null;
            var set = panel.notificationTempSet;
            if (!BountifulForageRules.IsAliveIl2Cpp(set)) return null;

            int count = set.Count;
            if (count <= 0) return null;

            var saved = new List<string>(count);
            var en = set.GetEnumerator();
            while (en.MoveNext())
            {
                string s = en.Current;
                if (!string.IsNullOrEmpty(s))
                    saved.Add(s);
            }

            set.Clear();
            if (!string.IsNullOrEmpty(keepKey))
            {
                set.Add(keepKey);
            }
            return saved;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string ExtractNewKeyAndRestoreTempSet(
            SystemNotificationPanel panel,
            List<string> saved,
            string keepKey)
        {
            string captured = null;
            if (!BountifulForageRules.IsAliveUnity(panel)) return null;
            var set = panel.notificationTempSet;
            if (!BountifulForageRules.IsAliveIl2Cpp(set)) return null;

            var en = set.GetEnumerator();
            while (en.MoveNext())
            {
                string s = en.Current;
                if (string.IsNullOrEmpty(s)) continue;
                if (!string.IsNullOrEmpty(keepKey) && string.Equals(s, keepKey, StringComparison.Ordinal))
                    continue;
                captured = s;
                break;
            }

            if (saved != null)
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    if (!string.IsNullOrEmpty(saved[i]))
                        set.Add(saved[i]);
                }
            }

            return captured;
        }
    }

    /// <summary>
    /// Tracks exact per-item success/failure inside an active PickPlant / OnCollectActionFinish
    /// forage scope so SystemNotificationPanel shows the true harvested count (e.g. "×5")
    /// without duplicate sound effects, log spam, or touching non-forage pickups.
    /// Primitive/reference ABI only (ptr, ptr, bool, bool -> bool).
    /// </summary>
    [HarmonyPatch(typeof(GameController), nameof(GameController.TryAddItemToCharacter))]
    public static class Patch_GameController_TryAddItemToCharacter
    {
        public static void Prefix(
            BasicCharacterController characterController,
            ItemData itemData,
            ref bool showNotificationFlag,
            out TryAddNotificationState __state)
        {
            __state = null;
            if (!ForageNotificationTracker.IsActive || !showNotificationFlag)
                return;

            try
            {
                HandlePrefix(characterController, itemData, ref showNotificationFlag, out __state);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("TryAddItemToCharacter.Prefix", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void HandlePrefix(
            BasicCharacterController characterController,
            ItemData itemData,
            ref bool showNotificationFlag,
            out TryAddNotificationState state)
        {
            state = null;
            var batch = ForageNotificationTracker.Current;
            if (batch == null) return;
            if (!BountifulForageRules.IsAliveUnity(characterController) || !characterController.isPlayer) return;
            if (!BountifulForageRules.IsAliveIl2Cpp(itemData)) return;

            int itemId = itemData.itemId;

            // Already notified once for this itemId, or this itemId already failed inventory fit in this batch:
            // suppress duplicate native notification/log/SFX and accumulate count in Postfix.
            if (batch.Items.ContainsKey(itemId) || batch.FailedItems.Contains(itemId))
            {
                showNotificationFlag = false;
                state = new TryAddNotificationState
                {
                    Batch = batch,
                    ItemId = itemId,
                    SuppressedNativeNotice = true
                };
                return;
            }

            // First attempt for this itemId in this forage batch: let native notification run once so
            // it creates/increments the side toast with exact game localization and plays SFX once.
            var notifPanel = SystemNotificationPanel._instance;
            var saved = ForageNotificationTracker.SnapshotAndClearTempSet(notifPanel, batch.InvFullKey);

            int preMassageCount = 0;
            var infoPanel = InformationMassagePanel._instance;
            if (BountifulForageRules.IsAliveUnity(infoPanel) && BountifulForageRules.IsAliveIl2Cpp(infoPanel.historyLines))
            {
                preMassageCount = infoPanel.historyLines.Count;
            }

            state = new TryAddNotificationState
            {
                Batch = batch,
                ItemId = itemId,
                IsFirstAttemptForItem = true,
                SavedTempSet = saved,
                PreMassageCount = preMassageCount
            };
        }

        public static void Postfix(bool __result, TryAddNotificationState __state)
        {
            if (__state == null) return;
            try
            {
                HandlePostfix(__result, __state);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("TryAddItemToCharacter.Postfix", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void HandlePostfix(bool added, TryAddNotificationState state)
        {
            var batch = state.Batch;
            if (batch == null) return;

            if (state.SuppressedNativeNotice)
            {
                if (added)
                {
                    if (batch.Items.TryGetValue(state.ItemId, out var notice) && notice != null)
                    {
                        notice.ExtraAddedCount++;
                    }
                }
                else
                {
                    batch.FailedItems.Add(state.ItemId);
                    if (!batch.InvFullNotified)
                    {
                        batch.NeedsDeferredInvFullNotice = true;
                    }
                }
                return;
            }

            if (!state.IsFirstAttemptForItem)
                return;

            var notifPanel = SystemNotificationPanel._instance;
            string capturedKey = ForageNotificationTracker.ExtractNewKeyAndRestoreTempSet(
                notifPanel,
                state.SavedTempSet,
                batch.InvFullKey);

            string capturedMassage = null;
            var infoPanel = InformationMassagePanel._instance;
            if (BountifulForageRules.IsAliveUnity(infoPanel) && BountifulForageRules.IsAliveIl2Cpp(infoPanel.historyLines))
            {
                int count = infoPanel.historyLines.Count;
                if (count > state.PreMassageCount && state.PreMassageCount >= 0)
                {
                    // Native TryAddItemToCharacter always logs the item obtained (or inv full) message first
                    // before any optional shared-backpack notice.
                    capturedMassage = infoPanel.historyLines[state.PreMassageCount];
                }
                else if (count > 0 && !string.IsNullOrEmpty(infoPanel.lastMassage))
                {
                    // If historyLines was already at maxLineCount (30), the newest line is at the end (or second-to-last if shared backpack notice followed).
                    if (!string.IsNullOrEmpty(capturedKey))
                    {
                        int minIdx = Math.Max(0, count - 4);
                        for (int idx = count - 1; idx >= minIdx; idx--)
                        {
                            string candidate = infoPanel.historyLines[idx];
                            if (!string.IsNullOrEmpty(candidate)
                                && string.Equals(SystemNotificationPanel.FlattenToSingleLine(candidate), capturedKey, StringComparison.Ordinal))
                            {
                                capturedMassage = candidate;
                                break;
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(capturedMassage))
                    {
                        capturedMassage = infoPanel.historyLines[count - 1];
                    }
                }
            }

            if (string.IsNullOrEmpty(capturedKey) && !string.IsNullOrEmpty(capturedMassage))
            {
                capturedKey = SystemNotificationPanel.FlattenToSingleLine(capturedMassage);
            }

            if (added)
            {
                batch.Items[state.ItemId] = new ForageNotificationBatch.ItemNotice
                {
                    NotificationKey = capturedKey,
                    RawMassageText = capturedMassage,
                    ExtraAddedCount = 0
                };
                batch.ItemOrder.Add(state.ItemId);
            }
            else
            {
                batch.FailedItems.Add(state.ItemId);
                bool wasAlreadyLogged = batch.InvFullLogged;
                batch.InvFullNotified = true;
                batch.InvFullLogged = true;
                if (!string.IsNullOrEmpty(capturedKey))
                {
                    batch.InvFullKey = capturedKey;
                }

                // If another item type in the same bush also failed (e.g. Wood failed, then Twig failed),
                // remove the duplicate "Inventory full" line from InformationMassagePanel.
                if (wasAlreadyLogged
                    && BountifulForageRules.IsAliveUnity(infoPanel)
                    && BountifulForageRules.IsAliveIl2Cpp(infoPanel.historyLines)
                    && infoPanel.historyLines.Count > state.PreMassageCount
                    && state.PreMassageCount >= 0)
                {
                    infoPanel.historyLines.RemoveAt(state.PreMassageCount);
                    infoPanel.lastMassage = infoPanel.historyLines.Count > 0
                        ? infoPanel.historyLines[infoPanel.historyLines.Count - 1]
                        : "";
                    infoPanel.RefreshDisplay();
                }
            }
        }
    }
}
