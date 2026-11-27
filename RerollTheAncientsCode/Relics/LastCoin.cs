using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Nonupeipe downside
[Pool(typeof(EventRelicPool))]
public sealed class LastCoin : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/nonupeipe.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/nonupeipe_outline.png");
    protected override string BigIconPath => PackedIconPath;

    // Zero while waiting, then the floor whose combat reward is capped.
    private int _rewardFloor;

    [SavedProperty]
    public int RewardFloor
    {
        get => _rewardFloor;
        set
        {
            AssertMutable();
            _rewardFloor = value;
            Status = IsUsedUp ? RelicStatus.Disabled : RelicStatus.Normal;
        }
    }

    public override bool IsUsedUp => RewardFloor != 0;

    public override Task BeforeCombatStart()
    {
        if (IsUsedUp) RewardFloor = -1;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (!IsUsedUp)
        {
            RewardFloor = Owner.RunState.TotalFloor;
            Flash();
        }
        return Task.CompletedTask;
    }

    public override bool TryModifyRewardsLate(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (player != Owner || room is not CombatRoom || RewardFloor != player.RunState.TotalFloor)
            return false;

        // Recovered stolen gold is the player's money, separate from the combat drop.
        if (rewards.RemoveAll(r => r is GoldReward { _wasGoldStolenBack: false }) == 0)
            return false;

        rewards.Add(new GoldReward(1, player));
        return true;
    }
}
