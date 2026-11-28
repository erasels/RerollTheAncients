using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>
/// Finds a different ancient for this act and handles the cost of rerolling.
/// </summary>
internal static class AncientReroll
{
    private static readonly SavedSpireField<IRunState, int> LastRerolledAct = new(() => -1, "RerollTheAncients_LastRerolledAct");

    // Checks if reroll can be shown.
    // Basically: Need an unused reroll, an ancient still offering boons and another applicable ancient.
    internal static bool CanOffer(AncientEventModel ancient)
    {
        var run = ancient.Owner!.RunState;
        return CurrentVisit(ancient) is { IsPreFinished: false } room
               && LastRerolledAct[run] != run.CurrentActIndex
               && RerollVoting.IsOpen(room, run)
               && !ancient.IsFinished && ancient.CurrentOptions.Any(option => !option.IsProceed)
               && Candidates(run, ancient.Id).Count > 0;
    }

    // Takes care of replacing the ancient while keeping the run history and map correct and saving the choice.
    // Also gives the downside, transition effect, showing complaint, etc.
    internal static async Task Replace(RunState run, AncientEventModel original)
    {
        // Get new ancient and apply downside.
        var replacement = run.Rng.UpFront.NextItem(Candidates(run, original.Id))!;
        var room = new EventRoom(replacement);
        var downside = AncientDownsides.GetDownside(original.Id);
        foreach (var player in run.Players)
            await downside.Apply(player);

        LastRerolledAct[run] = run.CurrentActIndex;
        run.Act._rooms.Ancient = replacement;
        // Reuse the original visit so run history shows the replacement ancient.
        run.CurrentMapPointHistoryEntry!.Rooms[0].ModelId = replacement.Id;

        // Save the cost and act marker before the replacement generates offers.
        await SaveManager.Instance.SaveRun(room);
        // Transition effect.
        await RerollTransition.Play(() => RunManager.Instance.EnterRoom(room));
        // Show the old ancient's complaint.
        if (run.CurrentRoom == room)
            AncientComplaint.ShowAfterReroll(original, room);
        
        // Update the ancient map node in top bar in Blitz. 
        if (run.GameMode == GameMode.Blitz)
        {
            var blitzPoint = NRun.Instance?.GlobalUi.TopBar.BlitzMap.MapPoints
                .FirstOrDefault(node => node.Point.coord == run.Map.StartingMapPoint.coord);
            blitzPoint?.UpdateIcon();
        }
        
        // Update ancient on Map.
        if (NMapScreen.Instance?._startingPointNode is NAncientMapPoint point)
        {
            point._ancient = replacement;
            point._icon.Texture = replacement.MapIcon;
            point._outline.Texture = replacement.MapIconOutline;
        }
    }
    
    // Only count this visit if the ancient on screen matches the room and the map history.
    internal static EventRoom? CurrentVisit(AncientEventModel ancient)
    {
        var run = ancient.Owner!.RunState;
        return run.CurrentRoom is EventRoom room && room.CanonicalEvent.Id == ancient.Id && room.LocalMutableEvent == ancient
               && run.CurrentMapPointHistoryEntry is { MapPointType: MapPointType.Ancient } history
               && history.Rooms.FirstOrDefault()?.ModelId == ancient.Id
            ? room
            : null;
    }
    
    // Gets ancients that can spawn.
    private static List<AncientEventModel> Candidates(IRunState run, ModelId original)
    {
        // For dev command.
        if (run.CurrentRoom is EventRoom room && RerollVoting.GetVisit(room).DebugCandidates is { } debug)
            return debug;

        // Only show reroll on Neow if there are modded act 1 ancients.
        var local = run.Act.GetUnlockedAncients(run.UnlockState);
        if (run.CurrentActIndex == 0)
        {
            // BaseLib registers act-one ancients during room generation, except in runs with modifiers.
            // The generated subset is gone on save/load.
            if (run.Modifiers.Count == 0)
                local = local.Concat(CustomContentDictionary.CustomAncients);
            return Eligible(local);
        }

        var shared = run.UnlockState.SharedAncients;
        var candidates = Eligible(local.Concat(shared));
        
        return candidates.Count != 0 ? candidates 
            : Eligible(run.Acts.SelectMany(act => act.GetUnlockedAncients(run.UnlockState)).Concat(shared)); // Sanity check if you somehow roll through all available ancients.

        // Filter for ancients that weren't already rolled and can spawn.
        List<AncientEventModel> Eligible(IEnumerable<AncientEventModel> source)
        {
            return source.Where(ancient => ancient.Id != original && ancient.IsAllowed(run)
                                                                  && (ancient is not CustomAncientModel custom || custom.IsValidForAct(run.Act)))
                .DistinctBy(ancient => ancient.Id).OrderBy(ancient => ancient.Id).ToList();
        }
    }

    // Checks if ancients is the result of a reroll.
    internal static bool IsReplacement(IRunState run, AbstractRoom? room)
    {
        return room is EventRoom { CanonicalEvent: AncientEventModel } &&
               LastRerolledAct[run] == run.CurrentActIndex &&
               run.CurrentMapPointHistoryEntry is { MapPointType: MapPointType.Ancient } history &&
               history.Rooms.FirstOrDefault()?.ModelId == room.ModelId && run.Act.Ancient.Id == room.ModelId;
    }
    
    // For dev command, make sure reroll is available and optionally force specific ancient to be rerolled to.
    internal static void PrepareDebugVisit(IRunState run, EventRoom room, List<AncientEventModel> candidates)
    {
        LastRerolledAct[run] = -1;
        RerollVoting.GetVisit(room).DebugCandidates = candidates;
    }
}
