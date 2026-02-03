using System.Collections.Generic;
using Nickel;
using System.Linq;
using FSPRO;
using Microsoft.Extensions.Logging;
using Shockah.Kokoro;

namespace Flipbop.EnemyPack2;
internal sealed class ReloadCostManager
{
    public ReloadCostManager()
    {
        ModEntry.Instance.KokoroApi.ActionCosts.RegisterResourceCostIcon(new ReloadCost(), ModEntry.Instance.reloadSprite.Sprite, ModEntry.Instance.reloadCostSprite.Sprite);
    }
}

internal sealed class ReloadCost : IKokoroApi.IV2.IActionCostsApi.IResource
{
    public string ResourceKey => "EnemyPack2::Reload";
    public int GetCurrentResourceAmount(State state, Combat combat)
    {
        return state.ship.Get(ModEntry.Instance.ReloadStatus.Status);
    }

    public void Pay(State s, Combat c, int amount)
    {
        c.QueueImmediate(new AStatus(){status = ModEntry.Instance.ReloadStatus.Status, statusAmount = -amount, targetPlayer = true});
    }

    public IReadOnlyList<Tooltip> GetTooltips(State state, Combat combat, int amount)
	    => [
		    new GlossaryTooltip($"action.{ModEntry.Instance.Package.Manifest.UniqueName}::ReloadCost")
		    {
			    Icon = ModEntry.Instance.reloadCostSprite.Sprite,
			    TitleColor = Colors.action,
			    Title = ModEntry.Instance.Localizations.Localize(["action", "ReloadCost", "name"]),
			    Description = ModEntry.Instance.Localizations.Localize(["action", "ReloadCost", "description"]),
			    vals = [amount]
		    }
	    ];
}
