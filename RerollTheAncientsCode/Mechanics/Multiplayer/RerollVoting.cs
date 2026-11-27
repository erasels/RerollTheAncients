using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

internal static class RerollVoting
{
    private static readonly ConditionalWeakTable<EventRoom, Visit> Visits = new();

    internal static bool IsOpen(EventRoom room, IRunState run)
    {
        return !Visits.GetOrCreateValue(room).Closed
               && (RunManager.Instance.RunLobby is not { } lobby || lobby.Players.Count == run.Players.Count);
    }

    internal static bool IsWaiting(AncientEventModel ancient)
    {
        return AncientReroll.CurrentVisit(ancient) is { } room && Visits.TryGetValue(room, out var visit)
                                                 && visit.Votes.Contains(ancient.Owner!.NetId);
    }

    internal static void Request(AncientEventModel ancient)
    {
        if (!AncientReroll.CanOffer(ancient) || IsWaiting(ancient))
            return;

        var run = ancient.Owner!.RunState;
        var message = new AncientRerollVote { Location = run.RunLocation };
        if (run.Players.Count > 1)
            RunManager.Instance.NetService.SendMessage(message);
        // Count the local vote immediately, including in solo runs.
        ReceiveVote(message, ancient.Owner!.NetId);
    }

    internal static void ReceiveVote(AncientRerollVote vote, ulong playerId)
    {
        var run = RunManager.Instance.State;
        if (run?.CurrentRoom is not EventRoom room || vote.Location != run.RunLocation
                                                   || room.CanonicalEvent is not AncientEventModel || run.GetPlayer(playerId) == null
                                                   || room.LocalMutableEvent is not AncientEventModel ancient || !AncientReroll.CanOffer(ancient))
            return;

        var visit = Visits.GetOrCreateValue(room);
        if (!visit.Votes.Add(playerId))
            return;
        if (visit.Votes.Count == run.Players.Count)
        {
            visit.Closed = true;
            RefreshButtons(ancient);
            TaskHelper.RunSafely(AncientReroll.Replace(run, ancient));
        }
        else if (LocalContext.IsMe(run.GetPlayer(playerId)!))
        {
            RefreshButtons(ancient);
        }
    }

    // Stop the vote once someone picked a relic option.
    internal static void CloseVoting()
    {
        if (RunManager.Instance.State?.CurrentRoom is not EventRoom { CanonicalEvent: AncientEventModel } room)
            return;
        var visit = Visits.GetOrCreateValue(room);
        if (visit.Closed)
            return;
        visit.Closed = true;
        visit.Votes.Clear();
        if (room.LocalMutableEvent is AncientEventModel ancient && !ancient.IsFinished)
            RefreshButtons(ancient);
    }

    private static void RefreshButtons(AncientEventModel ancient)
    {
        var node = NEventRoom.Instance;
        if (node?._event != ancient || node.Layout is not { } layout || !layout.OptionButtons.Any())
            return;
        layout.ClearOptions();
        layout.AddOptions(ancient.CurrentOptions);
        foreach (var button in layout.OptionButtons)
            button.EnableButton();
        layout.DefaultFocusedControl?.TryGrabFocus();
    }

    private sealed class Visit
    {
        public HashSet<ulong> Votes { get; } = [];
        public bool Closed { get; set; }
    }
}