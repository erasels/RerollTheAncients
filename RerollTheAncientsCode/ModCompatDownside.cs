using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using RerollTheAncients.RerollTheAncientsCode.Mechanics;

namespace RerollTheAncients.RerollTheAncientsCode;

public static class ModCompatDownside
{
    /// <summary>
    ///     Utility method for mods to add compat. Check the readme for an example.
    ///     Registers or replaces the reroll downside for an ancient.
    /// </summary>
    /// <param name="ancientId">ModelID of the ancient this downside will be for.</param>
    /// <param name="describe">Function to generate the description of the cost that is shown beneath the reroll button.</param>
    /// <param name="apply">Function for applying the downside.</param>
    /// <param name="hoverTips">Optional. Additional hovertips shown when hovering the reroll button for this ancient.</param>
    /// <example>
    /// <code><![CDATA[
    /// ModCompatDownside.RegisterDownside(
    ///     ModelDb.GetId<MyAncient>(),
    ///     () => ModelDb.Relic<Circlet>().Description.GetFormattedText(),
    ///     RelicCmd.Obtain<Circlet>);
    /// ]]></code>
    /// </example>
    public static void RegisterDownside(ModelId ancientId, Func<string> describe, Func<Player, Task> apply, Func<IEnumerable<IHoverTip>>? hoverTips = null)
    {
        ArgumentNullException.ThrowIfNull(describe);
        ArgumentNullException.ThrowIfNull(apply);
        AncientDownsides.RegisterDownside(ancientId, new AncientDownside(describe, apply)
        {
            GetHoverTips = hoverTips ?? (() => [])
        });
    }
}
