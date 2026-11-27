using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Orobas downside
[Pool(typeof(EventRelicPool))]
public sealed class IntenseCuriosity : CustomRelicModel
{
    private const int RewardsPerReroll = 2;
    private int _remaining = RewardsPerReroll;

    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/orobas.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/orobas_outline.png");
    protected override string BigIconPath => PackedIconPath;
    public override bool IsUsedUp => RemainingRewards == 0;
    public override bool ShowCounter => !IsUsedUp;
    public override int DisplayAmount => RemainingRewards;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Rewards", RewardsPerReroll)];

    [SavedProperty]
    public int RemainingRewards
    {
        get => _remaining;
        set
        {
            AssertMutable();
            _remaining = value;
            DynamicVars["Rewards"].BaseValue = value;
            Status = IsUsedUp ? RelicStatus.Disabled : RelicStatus.Normal;
            InvokeDisplayAmountChanged();
        }
    }

    // Small guard in case you somehow get this downside twice
    public static async Task Obtain(Player player)
    {
        if (player.GetRelic<IntenseCuriosity>() is { } existing)
        {
            existing.RemainingRewards += RewardsPerReroll;
            existing.Flash();
            return;
        }

        await RelicCmd.Obtain<IntenseCuriosity>(player);
    }

    public override Task AfterRewardTaken(Player player, Reward reward)
    {
        if (Owner == player && !IsUsedUp && reward is CardReward)
        {
            Flash();
            RemainingRewards--;
        }

        return Task.CompletedTask;
    }
}