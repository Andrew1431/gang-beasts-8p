using System;
using GB.Input;
using HarmonyLib;
using UnityEngine.InputSystem.Users;

namespace GangBeasts8P
{
    // The game rumbles a controller through its Input System device. Ours are virtual, so that
    // call reaches no hardware; these hooks repeat it on the real controller instead.
    [HarmonyPatch]
    internal static class Rumble
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(UnityInputSystemManager), nameof(UnityInputSystemManager.SetVibration),
            new[] { typeof(InputUser), typeof(float), typeof(float), typeof(float) },
            new[] { ArgumentType.Ref, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal })]
        private static void AfterSet(UnityInputSystemManager __instance, ref InputUser user, float lowFrequency, float highFrequency, float duration)
        {
            try
            {
                if (__instance.GetVibrationEnabled())
                {
                    PadManager.Instance?.StartRumble(__instance, __instance.GetUserIndex(ref user), lowFrequency, highFrequency, duration);
                }
            }
            catch (Exception e)
            {
                PadManager.ReportRumbleError(e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UnityInputSystemManager), nameof(UnityInputSystemManager.StopVibration),
            new[] { typeof(InputUser) }, new[] { ArgumentType.Ref })]
        private static void AfterStopUser(UnityInputSystemManager __instance, ref InputUser user)
        {
            try
            {
                PadManager.Instance?.StopRumble(__instance, __instance.GetUserIndex(ref user));
            }
            catch (Exception e)
            {
                PadManager.ReportRumbleError(e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UnityInputSystemManager), nameof(UnityInputSystemManager.StopVibration), new[] { typeof(int) })]
        private static void AfterStopIndex(UnityInputSystemManager __instance, int index)
        {
            try
            {
                PadManager.Instance?.StopRumble(__instance, index);
            }
            catch (Exception e)
            {
                PadManager.ReportRumbleError(e);
            }
        }
    }
}
