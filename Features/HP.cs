using System.Reflection;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Nickel;
using Shockah.Kokoro;

namespace Flipbop.EnemyPack2;

internal sealed class HPManager : IKokoroApi.IV2.IStatusRenderingApi.IHook
{
	
	public HPManager()
	{
		ModEntry.Instance.KokoroApi.StatusRendering.RegisterHook(this);
	}

	public static void ApplyPatches(IHarmony harmony, ILogger logger)
	{
		ModEntry.Instance.Harmony.Patch(
			original: AccessTools.DeclaredMethod(typeof(AStatus), nameof(AStatus.Begin)),
			postfix: new HarmonyMethod(MethodBase.GetCurrentMethod()!.DeclaringType!, nameof(AStatusHP_Begin_Postfix))
		);
		ModEntry.Instance.Harmony.Patch(
			original: AccessTools.DeclaredMethod(typeof(Ship), nameof(Ship.DirectHullDamage)),
			postfix: new HarmonyMethod(MethodBase.GetCurrentMethod()!.DeclaringType!, nameof(Ship_Damage_Postfix))
		);
	}
	public IKokoroApi.IV2.IStatusRenderingApi.IStatusInfoRenderer? OverrideStatusInfoRenderer(IKokoroApi.IV2.IStatusRenderingApi.IHook.IOverrideStatusInfoRendererArgs args)
	{
		if (args.Status != ModEntry.Instance.HPStatus.Status)
			return null;
		
		var colors = new Color[3];
		for (var i = 0; i < colors.Length; i++)
			colors[i] = GetColor(i);

		return ModEntry.Instance.KokoroApi.StatusRendering.MakeBarStatusInfoRenderer().SetSegments(colors).SetRows(1);

		Color GetColor(int i)
		{
			if (i >= args.Amount)
				return ModEntry.Instance.KokoroApi.StatusRendering.DefaultInactiveStatusBarColor;
			return Colors.redd;

		}
	}
	
	public static void AStatusHP_Begin_Postfix(AStatus __instance, State s, Combat c)
	{
		if (__instance.status != ModEntry.Instance.HPStatus.Status) return;
        
		var ship = __instance.targetPlayer ? s.ship : c.otherShip;
		if (ship.Get(ModEntry.Instance.HPStatus.Status) <= 3) return;
		ship.Set(ModEntry.Instance.HPStatus.Status, 3);
		if (ship.Get(ModEntry.Instance.HPStatus.Status) >= 0) return;
		ship.Set(ModEntry.Instance.HPStatus.Status, 0);
	}

	
	private static void Ship_Damage_Postfix(Ship __instance, State s, Combat c)
	{
		if (__instance.Get(ModEntry.Instance.HPStatus.Status) <= 0) return;
		if (__instance.isPlayerShip)
		{
			c.QueueImmediate(new AStatus() {status = ModEntry.Instance.HPStatus.Status, statusAmount = -1, targetPlayer = true, timer = 0.0});
			return;
		}
		c.QueueImmediate(new AStatus() {status = ModEntry.Instance.HPStatus.Status, statusAmount = -1, targetPlayer = false, timer = 0.0});
	}
}
