using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class VoltFilament
{
    private static ConfigEntry<float> _damageMultiplier = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _damageMultiplier = config.Bind("Volt Filament", "Damage Multiplier", 1.2f, "Vanilla is 1.25");
        _damageMultiplier.SettingChanged += (_, _) =>
        {
            if (Gameplay._instance)
                Gameplay._instance.zapDamageMult = _damageMultiplier.Value;
        };
    }
    

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    private static void ReduceDamageMult(Gameplay __instance)
    {
        __instance.zapDamageMult = _damageMultiplier.Value;
    }
}