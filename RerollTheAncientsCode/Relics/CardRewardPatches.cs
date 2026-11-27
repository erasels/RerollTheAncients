using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Rewards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

/// <summary>Patches to prevent skipping card rewards with Intense Curiosity.</summary>
[HarmonyPatch]
internal static class CardRewardPatches
{
    private static bool HasCuriosity(Player player)
    {
        return player.GetRelic<IntenseCuriosity>() is { IsUsedUp: false, IsMelted: false };
    }

    // Run after other relics have added alternatives like Sacrifice.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyCardRewardAlternatives))]
    private static void RemoveSkipOptions(Player player, CardReward cardReward, List<CardRewardAlternative> alternatives)
    {
        if (cardReward.IsPopulated && HasCuriosity(player))
            alternatives.RemoveAll(option => option.AfterSelected is
                PostAlternateCardRewardAction.EndSelectionAndCompleteReward or
                PostAlternateCardRewardAction.EndSelectionAndDoNotCompleteReward);
    }

    private static bool HasRequiredReward(NRewardsScreen screen)
    {
        var set = screen._rewardsSet;
        return HasCuriosity(set.Player) && set.Rewards.Any(reward => reward is CardReward { IsPopulated: true, SuccessfullySelected: false });
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRewardsScreen), nameof(NRewardsScreen.TryEnableProceedButton))]
    private static bool CheckProceedButton(NRewardsScreen __instance)
    {
        if (!HasRequiredReward(__instance))
            return true;

        __instance._proceedButton.Disable();
        return false;
    }

    // Opening the map from the top bar also gets out from the reward screen.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapPoint), "get_IsTravelable")]
    private static void CheckMapTravel(ref bool __result)
    {
        if (__result && NOverlayStack.Instance is { } stack)
            __result = !stack._overlays.OfType<NRewardsScreen>().Any(HasRequiredReward);
    }
}