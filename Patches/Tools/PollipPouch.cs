using System;
using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.FsmUtil;
using Object = UnityEngine.Object;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class PollipPouch
{
    private static ConfigEntry<bool> _flintslateSynergy = null!;
    private static ConfigEntry<bool> _plasmiumPhialSynergy = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _flintslateSynergy = config.Bind("Pollip Pouch", "Custom Flintslate Synergy", true, 
            "Venom Flintslate does the same amount of damage as regular Flintslate. Change requires reload.");
        _plasmiumPhialSynergy = config.Bind("Pollip Pouch", "Custom Plasium Phial Synergy", true,
            "Venom masks no longer expire on a timer, needle attacks while having purple masks inflict venom. Change requires reload");
    }
    
    
    private const string LifebloodVenomNailName = "Lifeblood Venom Nail";
    private static NailImbuementConfig? LifebloodVenomImbuement { get; set; }
    private static NailImbuementConfig? FlintslateVenomImbuement { get; set; }

    private static void SetLifebloodVenomImbuement()
    {
        var imbuement = HeroController.instance.NailImbuement;
        // Don't want to replace venom Flint Slate effect
        if (LifebloodVenomImbuement == null || imbuement.currentImbuement == FlintslateVenomImbuement ||
            imbuement.currentImbuement == LifebloodVenomImbuement)
            return;

        // Basically HeroImbuement.SetElement
        if (imbuement.CurrentElement == NailElements.Fire)
            EventRegister.SendEvent(EventRegisterEvents.FlintSlateExpire);

        imbuement.CurrentElement = NailElements.Poison;
        if (imbuement.spawnedParticles)
        {
            imbuement.spawnedParticles.StopParticleSystems();
            imbuement.spawnedParticles = null;
        }

        var oldConfig = imbuement.currentImbuement;
        imbuement.currentImbuement = LifebloodVenomImbuement;
        imbuement.imbuementTimeLeft = imbuement.currentImbuement.Duration;
        imbuement.spriteFlash.flashFocusHeal();

        if (imbuement.currentImbuement != oldConfig ||
            !imbuement.spriteFlash.IsFlashing(true, imbuement.flashingHandle))
        {
            var heroFlashing = imbuement.currentImbuement.HeroFlashing;
            imbuement.flashingHandle = imbuement.spriteFlash.Flash(heroFlashing.Colour, heroFlashing.Amount,
                heroFlashing.TimeUp, heroFlashing.StayTime, heroFlashing.TimeDown, 0f, true, 0, 1);
            if (imbuement.imbuedHeroLightRenderer)
                imbuement.imbuedHeroLightRenderer.color = imbuement.currentImbuement.ExtraHeroLightColor;

            if (imbuement.imbuedHeroLightGroup)
                imbuement.imbuedHeroLightGroup.FadeTo(1f, imbuement.imbuedHeroLightFadeInDuration);
        }

        if (imbuement.currentImbuement.HeroParticles)
        {
            imbuement.spawnedParticles = imbuement.currentImbuement.HeroParticles.Spawn(imbuement.transform.position);
            imbuement.spawnedParticles.PlayParticleSystems();
        }
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void VenomImbuementDamage(HeroController __instance)
    {
        foreach (var config in __instance.NailImbuement.nailConfigs)
        {
            if (config == null || config.name != "Venom Nail")
                continue;

            if (_plasmiumPhialSynergy.Value)
            {
                LifebloodVenomImbuement = Object.Instantiate(config);
                LifebloodVenomImbuement.NailDamageMultiplier = 1;
                LifebloodVenomImbuement.Duration = float.MaxValue;
                LifebloodVenomImbuement.name = LifebloodVenomNailName;
            }
            
            if (_flintslateSynergy.Value)
            {
                config.NailDamageMultiplier = Effects.FireNail.NailDamageMultiplier;
                FlintslateVenomImbuement = config;
            }
            
            RebalancePlugin.Logger.LogInfo("Applied venom damage change");
            return;
        }
    }

    [FsmMutator("Blue Health(Clone)", "blue_health_display")]
    public static void PlasmiumSynergy(Fsm fsm)
    {
        if (!_plasmiumPhialSynergy.Value)
            return;
        
        #region "State getting"

        var startingIdleState = fsm.MustGetState("Starting Idle?");

        var idleState = fsm.MustGetState("Idle");

        var frostedIdleState = fsm.MustGetState("Frosted Antic Idle");

        var purpleBreakState = fsm.MustGetState("Purple Break?");

        var boolTestIndex = startingIdleState.IndexLastActionOfType<BoolTest>();
        if (boolTestIndex == -1)
        {
            RebalancePlugin.Logger.LogWarning("Failed to find bool test in starting idle state in blue_health_display");
            boolTestIndex = purpleBreakState.Actions.Length;
        }

        var startTimerAction = startingIdleState.GetFirstActionOfType<StartGameplayTimer>();
        if (startTimerAction == null)
        {
            RebalancePlugin.Logger.LogError("Failed to find StartGameplayTimer");
            return;
        }

        #endregion

        // Last forever
        startTimerAction.Duration = float.MaxValue;

        Action<FsmStateAction> imbueIfVenomous = action =>
        {
            var isPoison = action.fsm.GetFsmBool("Is Poison");
            if (isPoison is { Value: true })
                SetLifebloodVenomImbuement();
        };

        // Apply the imbuement
        startingIdleState.InsertMethod(boolTestIndex, imbueIfVenomous);

        {
            var imbueNailState = fsm.AddState("Rebalance - Imbue Nail");
            imbueNailState.AddMethod(imbueIfVenomous);
            imbueNailState.AddTransition(FsmEvent.Finished.Name, idleState.name);
            // Reapply when Flintslate is depleted (This event is named in EventRegisterEvents)
            idleState.AddTransition("FLINT SLATE EXPIRE", imbueNailState.name);
        }
        {
            var imbueNailStateFrosted = fsm.AddState("Rebalance - Imbue Nail (Frosted)");
            imbueNailStateFrosted.AddMethod(imbueIfVenomous);
            imbueNailStateFrosted.AddTransition(FsmEvent.Finished.Name, frostedIdleState.name);
            frostedIdleState.AddTransition("FLINT SLATE EXPIRE", imbueNailStateFrosted.name);
        }
        // Prevent other purple hearts from being destroyed and breaking the UI
        var adjustState = fsm.GetState("Send Purple Adjust?");
        adjustState.RemoveFirstActionOfType<SendEventToRegisterV2>();

        // Reset imbuement if purple health goes to 0
        purpleBreakState.AddAction(new IntCompare
        {
            integer1 = fsm.GetFsmInt("Current HP"),
            integer2 = 0,
            greaterThan = FsmEvent.Finished,
            everyFrame = false
        });
        purpleBreakState.AddAction(new SetHeroNailImbuement
        {
            Target = new FsmOwnerDefault
            {
                OwnerOption = OwnerDefaultOption.SpecifyGameObject,
                gameObject = HeroController.instance.gameObject
            },
            Element = NailElements.None
        });
    }
}