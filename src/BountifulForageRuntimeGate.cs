using System;
using System.Runtime.CompilerServices;
using UnityEngine.SceneManagement;
using ZedZone.Net;

namespace ZedZone.BountifulForage
{
    /// <summary>
    /// Safe runtime world readiness gate.
    /// Reads ONLY raw _instance fields on panels (never lazy .instance getters that instantiate prefabs).
    /// </summary>
    public static class BountifulForageRuntimeGate
    {
        public static bool IsGameplayWorldReady()
        {
            return GetNotReadyReason() == null;
        }

        public static string GetNotReadyReason()
        {
            try
            {
                return GetNotReadyReasonInternal();
            }
            catch (Exception ex)
            {
                return "exception:" + ex.GetType().Name + ":" + ex.Message;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string GetNotReadyReasonInternal()
        {
            var gc = GameController.instance;
            if (!BountifulForageRules.IsAliveUnity(gc))
                return "gc_null";
            if (ReferenceEquals(gc.gameData, null) || gc.gameData.Pointer == IntPtr.Zero)
                return "gamedata_null";

            var igc = InGameController.instance;
            if (!BountifulForageRules.IsAliveUnity(igc))
                return "igc_null";

            try
            {
                if (igc.isReturningToMainMenu)
                    return "returning_to_main_menu";
            }
            catch { }

            try
            {
                var scene = SceneManager.GetActiveScene();
                if (string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
                    return "scene_main_menu";
            }
            catch { }

            string panelReason = GetLoadingPanelReasonSafe();
            if (panelReason != null)
                return panelReason;

            var player = gc.playerCharacter;
            if (!BountifulForageRules.IsAliveUnity(player))
                return "player_null";
            if (ReferenceEquals(player.characterData, null) || player.characterData.Pointer == IntPtr.Zero)
                return "player_data_null";

            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string GetLoadingPanelReasonSafe()
        {
            try
            {
                var lip = LoadingInfoPanel._instance;
                if (BountifulForageRules.IsAliveUnity(lip) && lip.gameObject.activeInHierarchy)
                    return "loading_info_panel_open";
            }
            catch { }

            try
            {
                var gip = GameInitPanel._instance;
                if (BountifulForageRules.IsAliveUnity(gip) && gip.gameObject.activeInHierarchy)
                    return "game_init_panel_open";
            }
            catch { }

            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsTypingInChatSafe()
        {
            try
            {
                return NetChatBar.isTypingChat;
            }
            catch
            {
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static HumanCharacterController GetLocalPlayerSafe()
        {
            try
            {
                var gc = GameController.instance;
                if (!BountifulForageRules.IsAliveUnity(gc)) return null;
                var player = gc.playerCharacter;
                return BountifulForageRules.IsAliveUnity(player) ? player : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
