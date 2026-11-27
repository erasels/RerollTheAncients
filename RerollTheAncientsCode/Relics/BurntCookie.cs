using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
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

    public override Task BeforeCombatStart()
    {
        if (Spent) return Task.CompletedTask;

        Flash();
        Spent = true;
        var candidates = Owner.PlayerCombatState!.AllCards.Where(card => card.IsUpgraded).ToList();
        for (var i = 0; i < 3 && candidates.Count > 0; i++)
        {
            var index = Owner.RunState.Rng.CombatCardSelection.NextInt(candidates.Count);
            CardCmd.Downgrade(candidates[index]);
            candidates.RemoveAt(index);
        }

        return Task.CompletedTask;
    }
}