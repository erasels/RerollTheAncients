using HarmonyLib;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Contains logic for the option/button on the ancient screen.</summary>
internal static class AncientRerollOption
{
    private const string OptionKey = "REROLL_THE_ANCIENTS.reroll";

    private static LocString Text(string entry)
    {
        return new LocString("events", $"{OptionKey}.{entry}");
    }

    // Append to the layout without being part of it so boon indices and offer history stay correct.
    [HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.AddOptions))]
    private static class AddButton
    {
        [HarmonyPrefix]
        private static void Prefix(NEventLayout __instance, ref IEnumerable<EventOption> options)
        {
            if (__instance._event is not AncientEventModel ancient || ancient.Owner == null || ancient.IsFinished)
                return;

            var multiplayer = ancient.Owner.RunState.Players.Count > 1;
            if (RerollVoting.IsWaiting(ancient))
            {
                var status = multiplayer ? "waiting" : "changing";
                options = [new EventOption(ancient, null, Text(status + ".title"), Text(status + ".description"), OptionKey, [])];
                return;
            }

            if (!AncientReroll.CanOffer(ancient))
                return;

            var downside = AncientDownsides.GetDownside(ancient.Id);
            var description = Text("description");
            description.Add("Downside", downside.Description);
            var title = Text(multiplayer ? "vote.title" : "title");
            var details = Text(multiplayer ? "vote.details" : "details");
            var button = new EventOption(ancient, () =>
            {
                RerollVoting.Request(ancient);
                return Task.CompletedTask;
            }, title, description, OptionKey, [new HoverTip(title, details), .. downside.GetHoverTips()]);
            options = options.Append(button);
        }
    }

    [HarmonyPatch(typeof(NEventRoom), nameof(NEventRoom.OptionButtonClicked))]
    private static class HandleButton
    {
        [HarmonyPrefix]
        private static bool Prefix(EventOption option)
        {
            if (option.TextKey != OptionKey)
                return true;

            // Chosen also debounces spamming the button.
            TaskHelper.RunSafely(option.Chosen());
            return false;
        }
    }
}