using System.ComponentModel;
using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;
using Rebalance.Lang;
using TeamCherry.Localization;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class DeadBugsPurse
{
    private static ConfigEntry<float> _retainedPercent = null!;

    private static void SetRetainedPercentage()
    {
        var gameplay = Gameplay._instance;
        if (gameplay == null)
            return;
        gameplay.deadPurseHoldPercent = _retainedPercent.Value / 100f;
    }

    public static void ConfigHandler(ConfigFile config)
    {
        _retainedPercent = config.Bind(
            "Dead Bugs Purse",
            "Percentage Retained", 
            100f,
            new ConfigDescription(
                "Percentage of rosaries retained upon death. Vanilla is 50", 
                new AcceptableValueRange<float>(0f, 100f)
                )
            );
        
        // For immediate change
        _retainedPercent.SettingChanged += (_, _) => { SetRetainedPercentage(); };
    }

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void ChangeDeathDropAmount(Gameplay __instance)
    {
        // For change on load
        SetRetainedPercentage();
    }
}