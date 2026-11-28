using HarmonyLib;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Adds the reroll panel to the ancient screen and handles clicks on the boons.</summary>
[HarmonyPatch]
internal static class AncientRerollOption
{
    // Add reroll panel if in ancient room and ancient can be rolled for.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.AddOptions))]
    private static void AddButton(NEventLayout __instance)
    {
        if (__instance is not NAncientEventLayout layout || layout._event is not AncientEventModel ancient)
            return;

        if (AncientReroll.CanOffer(ancient))
            layout.AddChild(new RerollPanel { Name = "RerollPanel" });
    }

    // Remove panel when it's over.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.ClearOptions))]
    private static void ClearButton(NEventLayout __instance)
    {
        if (__instance.GetNodeOrNull<RerollPanel>("RerollPanel") is not { } panel)
            return;

        __instance.RemoveChild(panel);
        panel.QueueFree();
    }

    // Turn a boon click into a vote while the party is deciding.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NEventRoom), nameof(NEventRoom.OptionButtonClicked))]
    private static bool ChooseBoon(NEventRoom __instance, EventOption option, int index)
    {
        if (__instance._event is not AncientEventModel ancient || AncientReroll.CurrentVisit(ancient) is not { } room)
            return true;

        // Ignore clicks on the old boons while the new ancient is spawning in.
        if (RerollVoting.GetVisit(room).Replacing)
            return false;

        // Let the game handle solo choices, ordinary event buttons and visits without a reroll.
        if (ancient.Owner!.RunState.Players.Count == 1 || option.IsProceed || option.IsLocked || !AncientReroll.CanOffer(ancient))
            return true;

        // Keeps track of selected boon during voting to resolve once done.
        RerollVoting.Select(ancient, index);
        return false;
    }
}