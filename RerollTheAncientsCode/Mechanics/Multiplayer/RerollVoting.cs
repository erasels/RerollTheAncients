using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

/// <summary>Keeps track of the party's choices until a consensus is reached.</summary>
internal static class RerollVoting
{
    // Boons use their position in the offer list. A reroll gets its own value.
    internal const int Reroll = -1;
    private static readonly ConditionalWeakTable<EventRoom, Visit> Visits = new();
    private static RunManager Manager => RunManager.Instance;
    private static bool IsHost => Manager.NetService.Type != NetGameType.Client;

    internal static Visit GetVisit(EventRoom room)
    {
        return Visits.GetOrCreateValue(room);
    }
    
    internal static bool IsOpen(EventRoom room, IRunState run)
    {
        return !GetVisit(room).Closed && (Manager.RunLobby is not { } lobby || lobby.Players.Count == run.Players.Count);
    }

    // Handles a click from the local player.
    internal static void Select(AncientEventModel ancient, int choice)
    {
        if (!AncientReroll.CanOffer(ancient))
            return;

        // No need for voting when playing solo.
        if (ancient.Owner!.RunState.Players.Count == 1)
        {
            var visit = GetVisit(AncientReroll.CurrentVisit(ancient)!);
            visit.Closed = true;
            visit.Replacing = true;
            TaskHelper.RunSafely(AncientReroll.Replace(Manager.State!, ancient));
            return;
        }

        // Host handles everyones vote.
        var request = new AncientRerollVote { Action = BallotAction.Select, Choice = choice, Location = Manager.State!.RunLocation };
        if (IsHost)
            ReceiveVote(request, Manager.NetService.NetId);
        else
            Manager.NetService.SendMessage(request);
    }

    // Send the host's update to others and apply the same update locally.
    private static void Publish(BallotAction action, ulong playerId = 0, int choice = 0)
    {
        var message = new AncientRerollVote { Action = action, PlayerId = playerId, Choice = choice, Location = Manager.State!.RunLocation };
        Manager.NetService.SendMessage(message);
        ReceiveVote(message, Manager.NetService.NetId);
    }

    // Checks incoming choices and carries out the result once everyone agrees on reroll or boons.
    internal static void ReceiveVote(AncientRerollVote message, ulong sender)
    {
        // Ignore late votes from a previous room or a vote that already ended.
        var run = Manager.State;
        if (run?.CurrentRoom is not EventRoom { CanonicalEvent: AncientEventModel } room || message.Location != run.RunLocation || run.Players.Count < 2)
            return;
        var visit = GetVisit(room);
        if (visit.Closed)
            return;

        // Handle selection from client.
        if (message.Action == BallotAction.Select)
        {
            if (!IsHost || run.GetPlayer(sender) is not { } player || room.LocalMutableEvent is not AncientEventModel ancient || !AncientReroll.CanOffer(ancient))
                return;

            // Players can have different offers, so check the boon against this player's list.
            var options = Manager.EventSynchronizer.GetEventForPlayer(player).CurrentOptions;
            var choice = message.Choice;
            if (choice != Reroll && (choice < 0 || choice >= options.Count || options[choice].IsLocked ||
                                    options[choice].IsProceed || options[choice].WillKillPlayer?.Invoke(player) == true))
                return;

            // Share the choice right away. Boon voters can each pick a different boon.
            Publish(BallotAction.Accepted, sender, choice);
            if (visit.Choices.Count == run.Players.Count)
            {
                if (visit.Choices.Values.All(value => value == Reroll))
                    Publish(BallotAction.Replace);
                else if (visit.Choices.Values.All(value => value >= 0))
                    Publish(BallotAction.Keep);
            }

            return;
        }

        // Client logic, receiving updates from host
        var hostId = Manager.NetService is INetClientGameService client ? client.NetClient?.HostNetId : Manager.NetService.NetId;
        if (sender != hostId)
            return;
        switch (message.Action)
        {
            case BallotAction.Accepted:
                // New choice replaces previous one
                visit.Choices[message.PlayerId] = message.Choice;
                break;
            case BallotAction.Cancel:
                visit.Closed = true;
                visit.Choices.Clear();
                break;
            case BallotAction.Keep:
            case BallotAction.Replace:
                visit.Closed = true;
                visit.Replacing = message.Action == BallotAction.Replace;
                
                // Remember local choice before clearing the votes so it can be given.
                var localChoice = visit.Choices.GetValueOrDefault(Manager.NetService.NetId, Reroll);
                visit.Choices.Clear();
                if (visit.Replacing)
                    TaskHelper.RunSafely(AncientReroll.Replace(run, (AncientEventModel)room.LocalMutableEvent));
                else if (localChoice >= 0)
                    Manager.EventSynchronizer.ChooseLocalOption(localChoice);
                break;
        }
    }

    // Cancel the vote if someone leaves to let everyone choose their boons normally.
    internal static void PeerLeft()
    {
        if (IsHost && Manager.State?.CurrentRoom is EventRoom room && Visits.TryGetValue(room, out var visit) && !visit.Closed)
            Publish(BallotAction.Cancel);
    }

    // Container for votes.
    internal sealed class Visit
    {
        internal bool Closed;
        internal bool Replacing;
        internal Dictionary<ulong, int> Choices { get; } = [];
        
        // For dev command.
        internal List<AncientEventModel>? DebugCandidates; 
    }
}