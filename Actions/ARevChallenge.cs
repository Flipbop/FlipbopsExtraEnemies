using System;
using FSPRO;
using Nickel;
using System.Collections.Generic;
using Flipbop.BOAF;


namespace Flipbop.EnemyPack2;

public sealed class ARevChallenge : CardAction
{
	public int choice;

	public override void Begin(G g, State s, Combat c)
	{
		if (c.otherShip.ai is RevEnemy rev) 
		{
			if (choice == 0)
			{
				rev.isChallanegActive = false; 
			}
			if (choice == 1)
			{  
				c.QueueImmediate(new AStatus(){status = Status.shield, mode = AStatusMode.Set, statusAmount = 0, targetPlayer = true, timer = 0.0});
				c.QueueImmediate(new AStatus(){status = Status.shield, mode = AStatusMode.Set, statusAmount = 0, targetPlayer = false, timer = 0.0});
				c.QueueImmediate(new AStatus(){status = ModEntry.Instance.HPStatus.Status, mode = AStatusMode.Set, statusAmount = 3, targetPlayer = true, timer = 0.0});
				c.QueueImmediate(new AStatus(){status = ModEntry.Instance.HPStatus.Status, mode = AStatusMode.Set, statusAmount = 3, targetPlayer = false, timer = 0.0});
				c.QueueImmediate(new AStatus(){status = ModEntry.Instance.DuelStatus.Status, mode = AStatusMode.Set, statusAmount = 1, targetPlayer = true, timer = 0.0});
				rev.isChallanegActive = true; 
				c.QueueImmediate(new AAddCard(){amount = 1, card = new ReloadCard(), destination = CardDestination.Hand});
				c.QueueImmediate(new AAddCard(){amount = 1, card = new BlockCard(), destination = CardDestination.Hand});
				c.QueueImmediate(new AAddCard(){amount = 1, card = new ShootCard(), destination = CardDestination.Hand});
			}
		}
	}
	
	public override List<Tooltip> GetTooltips(State s)
	{
		return new List<Tooltip>
		{
			new TTText(ModEntry.Instance.Localizations.Localize(["action", "RevChallenge", choice.ToString()]))
		};
	}
}
