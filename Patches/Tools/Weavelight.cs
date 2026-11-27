using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class Weavelight
{
    private static ConfigEntry<float> _regenMult = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _regenMult = config.Bind("Weavelight", "Regeneration Time Multiplier", 0.5f);
        _regenMult.SettingChanged += (_, _) =>
        {
            if (Gameplay._instance)
                Gameplay._instance.whiteRingSilkRegenTimeMultiplier = _regenMult.Value;
        };
    }
    
    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void IncreaseRegenSpeed(Gameplay __instance)
    {
        __instance.whiteRingSilkRegenTimeMultiplier = _regenMult.Value;
    }
}