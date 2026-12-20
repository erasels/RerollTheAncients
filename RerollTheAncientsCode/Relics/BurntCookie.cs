using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Tezcatara downside
[Pool(typeof(EventRelicPool))]
public sealed class BurntCookie : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/tezcatara.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/tezcatara_outline.png");
    protected override string BigIconPath => PackedIconPath;
    public override bool IsUsedUp => Spent;

    [SavedProperty]
    public bool Spent
    {
        get => Status == RelicStatus.Disabled;
        set => Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    public override async Task BeforeCombatStart()
    {
        if (Spent) return;

        Flash();
        Spent = true;
        var candidates = Owner.PlayerCombatState!.AllCards.Where(card => card.IsUpgraded).ToList();
        List<CardModel> downgraded = [];
        while (downgraded.Count < 3 && candidates.Count > 0)
        {
            var index = Owner.RunState.Rng.CombatCardSelection.NextInt(candidates.Count);
            CardCmd.Downgrade(candidates[index]);
            downgraded.Add(candidates[index]);
            candidates.RemoveAt(index);
        }

        if (downgraded.Count == 0) return;

        CardCmd.Preview(downgraded);
        await Cmd.CustomScaledWait(0.5f, 1f);
    }
}