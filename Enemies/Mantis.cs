using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Nanoray.PluginManager;
using Newtonsoft.Json;
using Nickel;

namespace Flipbop.EnemyPack2;

internal sealed class MantisEnemy : AI, IRegisterableEnemy
{
	[JsonProperty]
	private int aiCounter;
	
	public static void Register(IModHelper helper)
	{
		Type thisType = MethodBase.GetCurrentMethod()!.DeclaringType!;
		IRegisterableEnemy.MakeSetting(helper, helper.Content.Enemies.RegisterEnemy(new() {
			EnemyType = thisType,
			Name = ModEntry.Instance.AnyLocalizations.Bind(["ship","mantis"]).Localize,
			ShouldAppearOnMap = (_, map) => IRegisterableEnemy.IfEnabled(thisType, map is MapFirst ? BattleType.Normal : null)
		}));
		
	}

	public override void OnCombatStart(State s, Combat c)
	{
		c.bg = new BGUnderwater();
	}

	public override Ship BuildShipForSelf(State s)
	{
		character = new Character
		{
			type = "scrap"
		};
		List<Part> parts = [
			new Part {
				key = "cannon.left",
				type = PType.cannon,
				skin = "cannon_artemis_alt",
			},
			new Part()
			{
				key = "scaffold.left"	,
				type = PType.empty,
				skin = "scaffolding_asym"
			},
			new Part()
			{
				key	= "centerpiece.left",
				type = PType.wing,
				skin = "cockpit_drone"
			},
			new Part()
			{
				key = "cockpit",
				type = PType.cockpit,
				skin = "cockpit_pod"
			},
			new Part()
			{
				key	= "centerpiece.right",
				type = PType.wing,
				skin = "cockpit_drone",
				flip = true
			},
			new Part()
			{
				key = "scaffold.right"	,
				type = PType.empty,
				skin = "scaffolding_asym",
				flip = true
			},
			new Part {
				key = "cannon.right",
				type = PType.cannon,
				skin = "cannon_artemis_alt",
				flip = true
			},
		];
		return new Ship {
			x = 6,
			hull = 8,
			hullMax = 8,
			shieldMaxBase = 3,
			ai = this,
			chassisUnder = "chassis",
			parts = parts
		};
	}

	public override EnemyDecision PickNextIntent(State s, Combat c, Ship ownShip)
	{
		return MoveSet(aiCounter++, () => new EnemyDecision
		{
			actions = AIHelpers.MoveToAimAt(s, ownShip, s.ship, "cannon.left"),
			intents =
			[
				new IntentAttack()
				{
					key = "cannon.left",
					damage = 3,
				},
				new IntentAttack()
				{
					key = "cannon.right",
					damage = 1,
				}
			]

		}, () => new EnemyDecision
		{
			actions = AIHelpers.MoveToAimAt(s, ownShip, s.ship, "cannon.right"),
			intents =
			[
				new IntentAttack()
				{
					key = "cannon.right",
					damage = 3,
				},
				new IntentAttack()
				{
					key = "cannon.left",
					damage = 1,
				}
			]
		}, () => new EnemyDecision
		{
			actions = AIHelpers.MoveToAimAt(s, ownShip, s.ship, "cockpit"),
			intents =
			[
				new IntentStatus()
				{
					key = "cockpit",
					amount = 1,
					status = Status.powerdrive,
					targetSelf = true
				},
				new IntentStatus()
				{
					key = "centerpiece.right",
					amount = 1,
					status = Status.tempShield,
					targetSelf = true
				},
				new IntentStatus()
				{
					key = "centerpiece.left",
					amount = 1,
					status = Status.shield,
					targetSelf = true
				},
			]
		});
	}
}
