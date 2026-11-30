using BaseLib.Abstracts;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Pael downside
[Pool(typeof(EventRelicPool))]
public sealed class StickyResidue : CustomRelicModel
{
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

    internal bool RequiresRest() => !Spent && !IsMelted && 
                                    Owner.RunState.CurrentMapPoint?.Children.Any(child => child.PointType == MapPointType.Boss) == true; // Direct connection to boss node.

    public override Task AfterRestSiteHeal(Player player, bool isMimicked)
    {
        if (player == Owner && !isMimicked && RequiresRest())
        {
            Flash();
            Spent = true;
        }
        return Task.CompletedTask;
    }
}

// Filter after all Generate postfixes have added their options.
[HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.Generate))]
internal static class ForcedPreBossRestPatch
{
    [HarmonyFinalizer]
    private static void Finalizer(Player player, List<RestSiteOption> __result, Exception? __exception)
    {
        if (__exception != null || !player.Relics.OfType<StickyResidue>().Any(relic => relic.RequiresRest()))
            return;

        var rest = __result.OfType<HealRestSiteOption>().FirstOrDefault() ?? new HealRestSiteOption(player);
        // Another modded wackyness guard.
        if (rest.IsEnabled)
        {
            __result.Clear();
            __result.Add(rest);
        }
    }
}
