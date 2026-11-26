using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace ZedZone.BountifulForage.Patches
{
    internal static class UiInputGateHelpers
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool IsLocalPlayerInput(CharacterInput input)
        {
            if (!BountifulForageRules.IsAliveUnity(input)) return false;
            var inst = CharacterInput.instance;
            return BountifulForageRules.IsAliveUnity(inst) && inst.Pointer == input.Pointer;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool IsLocalPlayerController(BasicCharacterController controller)
        {
            var player = BountifulForageRuntimeGate.GetLocalPlayerSafe();
            if (!BountifulForageRules.IsAliveUnity(player) || !BountifulForageRules.IsAliveUnity(controller))
                return false;
            return controller.Pointer == player.Pointer;
        }
    }

    [HarmonyPatch]
    public static class Patch_CharacterInput_MouseGates
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var m1 = AccessTools.PropertyGetter(typeof(CharacterInput), "CanPressMouse");
            if (m1 != null) yield return m1;
            var m2 = AccessTools.PropertyGetter(typeof(CharacterInput), "CanControlMouseActions");
            if (m2 != null) yield return m2;
        }

        public static bool Prefix(CharacterInput __instance, ref bool __result)
        {
            try
            {
                if (!BountifulForageUI.ShouldBlockPlayerMouse()) return true;
                if (!UiInputGateHelpers.IsLocalPlayerInput(__instance)) return true;
                __result = false;
                return false;
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("CharacterInput.MouseGates", ex);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(CharacterInput), "UpdateCameraZoom")]
    public static class Patch_CharacterInput_UpdateCameraZoom
    {
        public static bool Prefix(CharacterInput __instance)
        {
            try
            {
                if (!BountifulForageUI.ShouldBlockPlayerMouse()) return true;
                return !UiInputGateHelpers.IsLocalPlayerInput(__instance);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("CharacterInput.UpdateCameraZoom", ex);
                return true;
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_HumanCharacterController_UiFireGate
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            // Patch concrete Human overrides only; never detour base stubs that IL2CPP may merge.
            var m1 = AccessTools.DeclaredMethod(typeof(HumanCharacterController), "Fire");
            if (m1 != null) yield return m1;
            var m2 = AccessTools.DeclaredMethod(typeof(HumanCharacterController), "Fire_Gun");
            if (m2 != null) yield return m2;
            var m3 = AccessTools.DeclaredMethod(typeof(HumanCharacterController), "MeleeAttack");
            if (m3 != null) yield return m3;
            var m4 = AccessTools.DeclaredMethod(typeof(HumanCharacterController), "OnMeleeWeaponFireHold");
            if (m4 != null) yield return m4;
        }

        public static bool Prefix(BasicCharacterController __instance)
        {
            try
            {
                if (!BountifulForageUI.ShouldBlockPlayerMouse()) return true;
                return !UiInputGateHelpers.IsLocalPlayerController(__instance);
            }
            catch (Exception ex)
            {
                BountifulForagePlugin.LogOnce("HumanCharacterController.UiFireGate", ex);
                return true;
            }
        }
    }
}
