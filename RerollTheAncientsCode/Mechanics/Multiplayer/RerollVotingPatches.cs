using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

[HarmonyPatch]
internal static class RerollVotingPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.InitializeShared))]
    private static void RegisterVote(RunManager __instance)
    {
        __instance.RunLocationTargetedBuffer.RegisterMessageHandler<AncientRerollVote>(RerollVoting.ReceiveVote);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(EventSynchronizer), nameof(EventSynchronizer.Dispose))]
    private static void UnregisterVote(EventSynchronizer __instance)
    {
        __instance._messageBuffer.UnregisterMessageHandler<AncientRerollVote>(RerollVoting.ReceiveVote);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(EventSynchronizer), nameof(EventSynchronizer.ChooseLocalOption))]
    private static bool AllowLocalChoice(EventSynchronizer __instance)
    {
        return __instance.GetLocalEvent() is not AncientEventModel ancient || !RerollVoting.IsWaiting(ancient);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(EventSynchronizer), nameof(EventSynchronizer.ChooseOptionForEvent))]
    private static void OrdinaryChoice()
    {
        RerollVoting.CloseVoting();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(EventSynchronizer), nameof(EventSynchronizer.PlayerVotedForSharedOptionIndex))]
    private static void OrdinaryVote()
    {
        RerollVoting.CloseVoting();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.RemotePlayerDisconnected))]
    private static void PeerLeft()
    {
        RerollVoting.CloseVoting();
    }
}
