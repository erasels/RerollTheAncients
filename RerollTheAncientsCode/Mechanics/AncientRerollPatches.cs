using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>
/// Patches to take care of getting the new ancient room working correctly.
/// EnterRoom creates a fresh network location and event synchronizer on all peers.
/// The map floor itself has already been entered, healed, and counted.
/// </summary>
[HarmonyPatch]
internal static class AncientRerollPatches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeRoomEntered))]
    private static bool BeforeEntry(IRunState runState, AbstractRoom room, ref Task __result)
    {
        return RunRoomEntryHooks(runState, room, ref __result);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered))]
    private static bool AfterEntry(IRunState runState, AbstractRoom room, ref Task __result)
    {
        return RunRoomEntryHooks(runState, room, ref __result);
    }

    private static bool RunRoomEntryHooks(IRunState runState, AbstractRoom room, ref Task __result)
    {
        if (!AncientReroll.IsReplacement(runState, room))
            return true;
        __result = Task.CompletedTask;
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ActModel), nameof(ActModel.MarkRoomVisited))]
    private static bool CountVisit(RoomType roomType)
    {
        var run = RunManager.Instance.State;
        return roomType != RoomType.Event || run == null || !AncientReroll.IsReplacement(run, run.CurrentRoom);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(AncientEventModel), "BeforeEventStarted")]
    private static void BaseAncientHeal(AncientEventModel __instance, ref bool isPreFinished)
    {
        SkipSecondHeal(__instance, ref isPreFinished);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CustomAncientModel), "BeforeEventStarted")]
    private static void CustomAncientHeal(CustomAncientModel __instance, ref bool isPreFinished)
    {
        SkipSecondHeal(__instance, ref isPreFinished);
    }

    private static void SkipSecondHeal(AncientEventModel __instance, ref bool isPreFinished)
    {
        var run = __instance.Owner!.RunState;
        if (AncientReroll.IsReplacement(run, run.CurrentRoom))
            isPreFinished = true;
    }
}