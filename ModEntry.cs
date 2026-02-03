using HarmonyLib;
using Microsoft.Extensions.Logging;
using Nanoray.PluginManager;
using Nickel;
using Nickel.Common;
using Shockah.Kokoro;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Flipbop.BOAF;
using Flipbop.Rosa;

namespace Flipbop.EnemyPack2;

public sealed class ModEntry : SimpleMod
{
	internal static ModEntry Instance { get; private set; } = null!;
	internal readonly IEnemyPack2Api Api = new ApiImplementation();

	internal IHarmony Harmony { get; }
	internal IKokoroApi.IV2 KokoroApi { get; }
	public LocalDB localDB { get; set; } = null!;

	internal ILocalizationProvider<IReadOnlyList<string>> AnyLocalizations { get; }
	internal ILocaleBoundNonNullLocalizationProvider<IReadOnlyList<string>> Localizations { get; }
	internal List<IModSettingsApi.IModSetting> SettingsEntries = [];

	internal ModSettings ModSettings = new();

	internal INonPlayableCharacterEntryV2 FishBreathCharacter { get; }
	internal INonPlayableCharacterEntryV2 RevCharacter { get; }
	
	internal IDeckEntry RevDeck { get; }

	internal IStatusEntry ReloadStatus { get; }
	internal IStatusEntry HPStatus { get; }
	internal IStatusEntry DuelStatus { get; }
	internal ISpriteEntry duelSprite { get; }
	internal ISpriteEntry hpSprite { get; }
	internal ISpriteEntry reloadSprite { get; }
	internal ISpriteEntry reloadCostSprite { get; }


	public IModHelper helper { get; }
	

	internal static IReadOnlyList<Type> SpecialCardTypes { get; } = [
		typeof(ReloadCard),
		typeof(BlockCard),
		typeof(ShootCard),
	];
	internal static IReadOnlyList<Type> CommonArtifacts { get; } = [
		
	];
	
	internal static IReadOnlyList<Type> MidrowObjects { get; } =
	[
		typeof(FishingHook),
		
	];
	
	internal static IReadOnlyList<Type> EnemyTypes { get; } =
	[
		typeof(RevEnemy),
		typeof(FishGuyEnemy),
		typeof(MantisEnemy),
	];

	internal static readonly IEnumerable<Type> RegisterableTypes
		= [..SpecialCardTypes, ..CommonArtifacts, ..MidrowObjects];
	

	public ModEntry(IPluginPackage<IModManifest> package, IModHelper helper, ILogger logger) : base(package, helper, logger)
	{
		this.helper = helper;
		

		Instance = this;
		Harmony = helper.Utilities.Harmony;
		KokoroApi = helper.ModRegistry.GetApi<IKokoroApi>("Shockah.Kokoro")!.V2;
		ModSettings = helper.Storage.LoadJson<ModSettings>(helper.Storage.GetMainStorageFile("json"));

		reloadSprite = helper.Content.Sprites.RegisterSprite(package.PackageRoot.GetRelativeFile("assets/Status/Reload.png"));
		reloadCostSprite = helper.Content.Sprites.RegisterSprite(package.PackageRoot.GetRelativeFile("assets/Icons/ReloadCost.png"));
		hpSprite = helper.Content.Sprites.RegisterSprite(package.PackageRoot.GetRelativeFile("assets/Status/HP.png"));
		duelSprite = helper.Content.Sprites.RegisterSprite(package.PackageRoot.GetRelativeFile("assets/Status/Duel.png"));

		
		helper.Events.OnModLoadPhaseFinished += (_, phase) =>
		{
			if (phase != ModLoadPhase.AfterDbInit)
				return;
			foreach (Type type in EnemyTypes) {
				AccessTools.DeclaredMethod(type, nameof(IRegisterableEnemy.Register))?.Invoke(null, [helper]);
			}

			localDB = new(helper, package);

		};
		helper.Events.OnLoadStringsForLocale += (_, thing) =>
		{
			foreach (KeyValuePair<string, string> entry in localDB.GetLocalizationResults())
			{
				thing.Localizations[entry.Key] = entry.Value;
			}
		};
		
		this.AnyLocalizations = new JsonLocalizationProvider(
			tokenExtractor: new SimpleLocalizationTokenExtractor(),
			localeStreamFunction: locale => package.PackageRoot.GetRelativeFile($"i18n/main-{locale}.json").OpenRead()
		);
		this.Localizations = new MissingPlaceholderLocalizationProvider<IReadOnlyList<string>>(
			new CurrentLocaleOrEnglishLocalizationProvider<IReadOnlyList<string>>(this.AnyLocalizations)
		);
		
		foreach (var registerableType in RegisterableTypes)
			AccessTools.DeclaredMethod(registerableType, nameof(IRegisterable.Register))?.Invoke(null, [package, helper]);
		
		ReloadManager.ApplyPatches(Harmony, logger);
		HPManager.ApplyPatches(Harmony, logger);
		DuelManager.ApplyPatches(Harmony, logger);

		
		RevDeck = helper.Content.Decks.RegisterDeck("Rev", new()
		{
			Definition = new() { color = new("e0ad00"), titleColor = Colors.white },
			DefaultCardArt = StableSpr.cards_colorless,
			BorderSprite = helper.Content.Sprites.RegisterSprite(package.PackageRoot.GetRelativeFile("assets/Character/Rev/CardFrame.png")).Sprite,
			Name = this.AnyLocalizations.Bind(["Rev","character", "name"]).Localize,
		});
		
		FishBreathCharacter = helper.Content.Characters.V2.RegisterNonPlayableCharacter("FishBreath", new NonPlayableCharacterConfigurationV2()
		{
			CharacterType = "fishguy",
			Name = AnyLocalizations.Bind(["character", "fishguy"]).Localize,
			
		});
		helper.Content.Characters.V2.RegisterCharacterAnimation(new CharacterAnimationConfigurationV2()
		{
			CharacterType = FishBreathCharacter.CharacterType,
			LoopTag = "neutral",
			Frames = Enumerable.Range(0, 5)
				.Select(i =>
					helper.Content.Sprites
						.RegisterSprite(package.PackageRoot.GetRelativeFile($"assets/Character/FishGuy/{i}.png")).Sprite)
				.ToList()
		});
		RevCharacter = helper.Content.Characters.V2.RegisterNonPlayableCharacter("Rev", new NonPlayableCharacterConfigurationV2()
		{
			CharacterType = "rev",
			Name = AnyLocalizations.Bind(["character", "rev"]).Localize,
			
		});
		helper.Content.Characters.V2.RegisterCharacterAnimation(new CharacterAnimationConfigurationV2()
		{
			CharacterType = RevCharacter.CharacterType,
			LoopTag = "neutral",
			Frames = Enumerable.Range(0, 5)
				.Select(i =>
					helper.Content.Sprites
						.RegisterSprite(package.PackageRoot.GetRelativeFile($"assets/Character/Rev/Neutral/{i}.png")).Sprite)
				.ToList()
		});
		helper.Content.Characters.V2.RegisterCharacterAnimation(new CharacterAnimationConfigurationV2()
		{
			CharacterType = RevCharacter.CharacterType,
			LoopTag = "squint",
			Frames = Enumerable.Range(0, 5)
				.Select(i =>
					helper.Content.Sprites
						.RegisterSprite(package.PackageRoot.GetRelativeFile($"assets/Character/Rev/Squint/{i}.png")).Sprite)
				.ToList()
		});
		
		ReloadStatus = ModEntry.Instance.Helper.Content.Statuses.RegisterStatus("Reload", new()
		{
			Definition = new()
			{
				icon = reloadSprite.Sprite,
				color = new("e0ad00"),
				isGood = true,
			},
			Name = AnyLocalizations.Bind(["status", "Reload", "name"]).Localize,
			Description = AnyLocalizations.Bind(["status", "Reload", "description"])
				.Localize
		});
		HPStatus = ModEntry.Instance.Helper.Content.Statuses.RegisterStatus("Lives", new()
		{
			Definition = new()
			{
				icon = hpSprite.Sprite,
				color = Colors.redd,
				isGood = true,
			},
			Name = AnyLocalizations.Bind(["status", "HP", "name"]).Localize,
			Description = AnyLocalizations.Bind(["status", "HP", "description"])
				.Localize
		});
		DuelStatus = ModEntry.Instance.Helper.Content.Statuses.RegisterStatus("Duel", new()
		{
			Definition = new()
			{
				icon = duelSprite.Sprite,
				color = new Color("9b1100"),
				isGood = false,
			},
			Name = AnyLocalizations.Bind(["status", "Duel", "name"]).Localize,
			Description = AnyLocalizations.Bind(["status", "Duel", "description"])
				.Localize
		});

		EventsModded.Register(helper);
		
		_ = new RevDialogue();
		_ = new ReloadManager();
		_ = new ReloadCostManager();
		_ = new HPManager();
		_ = new DuelManager();
		SetUpModSettings(helper);
	}

	public override object? GetApi(IModManifest requestingMod)
		=> new ApiImplementation();

	internal static Rarity GetCardRarity(Type type)
	{
		return Rarity.common;
	}

	internal static ArtifactPool[] GetArtifactPools(Type type)
	{
		if (CommonArtifacts.Contains(type))
			return [ArtifactPool.Common];
		return [];
	}
	private void SetUpModSettings(IModHelper helper) {
		if (helper.ModRegistry.GetApi<IModSettingsApi>("Nickel.ModSettings") is { } settingsApi) {
			settingsApi.RegisterModSettings(settingsApi.MakeList(SettingsEntries)
				.SubscribeToOnMenuClose(_ => {
					helper.Storage.SaveJson(helper.Storage.GetMainStorageFile("json"), ModSettings);
				}));
		}
	}
}
