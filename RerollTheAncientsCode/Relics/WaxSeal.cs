using BaseLib.Abstracts;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Pael downside (I know melting is actually a Tez thing, but it fits)
[Pool(typeof(EventRelicPool))]
public sealed class WaxSeal : CustomRelicModel
{
    // Save the melting relic independently
    internal static SavedSpireField<RelicModel, int> CombatsLeft { get; private set; } = null!;

    internal static void RegisterSaveField()
    {
        CombatsLeft = new SavedSpireField<RelicModel, int>(() => 0, "RerollTheAncients_WaxCombatsLeft");
    }

    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/pael.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/pael_outline.png");
    protected override string BigIconPath => PackedIconPath;

    public override bool IsUsedUp => Spent;

    [SavedProperty]
    public bool Spent
    {
        get => Status == RelicStatus.Disabled;
        set => Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    internal static void Seal(Player player, RelicModel relic)
    {
        if (relic.Rarity is not (RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare)) 
            return;
        
        var seal = player.Relics.OfType<WaxSeal>().FirstOrDefault(s => !s.Spent);
        if (seal == null || CombatsLeft[relic] > 0) return;

        relic.IsWax = true;
        CombatsLeft[relic] = 3;
        seal.Flash();
        seal.Spent = true;
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner.GetRelic<WaxSeal>() != this) 
            return;

        foreach (var relic in Owner.Relics.Where(r => CombatsLeft[r] > 0).ToList())
            if (--CombatsLeft[relic] == 0 && !relic.IsMelted)
                await RelicCmd.Melt(relic);
    }
}

[HarmonyPatch(typeof(RelicReward), "OnSelect")]
internal static class WaxRelicRewardPatch
{
    private static void Prefix(RelicReward __instance)
    {
        WaxSeal.Seal(__instance.Player, __instance.Relic!);
    }
}

// Treasure chests award their relic directly, outside RelicReward.OnSelect.
[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
internal static class WaxChestRewardPatch
{
    private static void Prefix(RelicModel relic, Player player)
    {
        if (player.RunState.CurrentRoom is TreasureRoom)
            WaxSeal.Seal(player, relic);
    }
}

// Toy Box melts the first wax relic in inventory. Keep its timer independent of Toy Box.
[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Melt))]
internal static class WaxMeltPatch
{
    [HarmonyPrefix]
    private static bool Prefix(ref RelicModel relic, ref Task __result)
    {
        if (WaxSeal.CombatsLeft[relic] == 0) 
            return true;
        
        var other = relic.Owner.Relics.FirstOrDefault(r => r is { IsWax: true, IsMelted: false } && WaxSeal.CombatsLeft[r] == 0);
        if (other != null)
        {
            relic = other;
            return true;
        }

        __result = Task.CompletedTask;
        return false;
    }
}
