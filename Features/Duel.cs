using System.Reflection;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Nickel;
using Shockah.Kokoro;

namespace Flipbop.EnemyPack2;

internal sealed class DuelManager : IKokoroApi.IV2.IStatusRenderingApi.IHook
{
	
	public DuelManager()
	{
		ModEntry.Instance.KokoroApi.StatusRendering.RegisterHook(this);
	}

	public static void ApplyPatches(IHarmony harmony, ILogger logger)
	{
		ModEntry.Instance.Harmony.Patch(
			original: AccessTools.DeclaredMethod(typeof(Artifact), nameof(Artifact.OnTurnStart)),
			postfix: new HarmonyMethod(MethodBase.GetCurrentMethod()!.DeclaringType!, nameof(ATurnStartDuel_Begin_Postfix))
		);
	}
	
	public static void ATurnStartDuel_Begin_Postfix(AStatus __instance, State s, Combat c)
	{
		if (__instance.status != ModEntry.Instance.DuelStatus.Status) return;

		s.ship.baseDraw = 0;
	}

}
