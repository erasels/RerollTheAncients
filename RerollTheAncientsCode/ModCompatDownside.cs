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
