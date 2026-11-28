using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

/// <summary>
/// Hooks for voting in MP.
/// </summary>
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

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.RemotePlayerDisconnected))]
    private static void PeerLeft()
    {
        RerollVoting.PeerLeft();
    }
}