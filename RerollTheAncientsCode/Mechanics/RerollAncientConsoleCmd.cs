using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Opens an ancient room with a fresh reroll for testing.</summary>
public class RerollAncientConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "rerollancient";
    public override string Args => "[starting ancient] [replacement ancient]";
    public override string Description => "Visit an ancient with a fresh reroll. Optionally choose who appears after the reroll.";
    public override bool IsNetworked => true;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer?.RunState is not RunState run)
            return new CmdResult(false, "Start a run first.");
        if (args.Length > 2)
            return new CmdResult(false, $"Usage: {CmdName} {Args}");

        var ancients = ModelDb.AllAncients.OrderBy(ancient => ancient.Id).ToList();

        AncientEventModel? Find(string id)
        {
            return ancients.FirstOrDefault(ancient => ancient.Id.Entry.Equals(id, StringComparison.OrdinalIgnoreCase));
        }

        var start = args.Length > 0 ? Find(args[0]) : run.Act.Ancient;
        if (start == null)
            return new CmdResult(false, "Unknown starting ancient.");
        var candidates = ancients.Where(ancient => ancient.Id != start.Id).ToList();
        if (args.Length == 2)
        {
            if (Find(args[1]) is not { } replacement || replacement.Id == start.Id)
                return new CmdResult(false, "Choose a different, valid replacement ancient.");
            candidates = [replacement];
        }

        if (candidates.Count == 0)
            return new CmdResult(false, "No replacement ancient available.");

        // Open the same visit on every peer like the game's ancient command.
        var room = new EventRoom(start);
        AncientReroll.PrepareDebugVisit(run, room, candidates);
        run.Act._rooms.Ancient = start;
        run.AppendToMapPointHistory(MapPointType.Ancient, RoomType.Event, start.Id);
        return new CmdResult(RunManager.Instance.EnterRoom(room), true, $"Opening {start.Id.Entry} with a reroll.");
    }

    public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
    {
        if (args.Length > 2)
            return base.GetArgumentCompletions(player, args);
        var ids = ModelDb.AllAncients.Select(ancient => ancient.Id.Entry);
        if (args.Length == 2)
            ids = ids.Where(id => !id.Equals(args[0], StringComparison.OrdinalIgnoreCase));
        return CompleteArgument(ids, args.SkipLast(1).ToArray(), args.LastOrDefault() ?? "");
    }
}