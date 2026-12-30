using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class SnitchPick
{
    private static ConfigEntry<float> _damageMultiplier = null!;
    private static ConfigEntry<bool> _genExtraRosaries = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _genExtraRosaries = config.Bind(
            "Snitch Pick",
            "Generate Extra Rosaries",
            true,
            "Generates extra rosaries when enemies are hit by Clawline, instead of taking from the regular amount dropped");

        _damageMultiplier = config.Bind(
            "Snitch Pick",
            "Damage Multiplier",
            1.0f,
            "Amount of damage dealt by snitch pick Clawline hit, as a multiple of nail damage");
    }

    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.StealCurrency))]
    [HarmonyPrefix]
    private static void StoreInitialRosaries(HealthManager __instance, out InitialRosaries __state)
    {
        __state = new InitialRosaries
        {
            Small = __instance.smallGeoDrops,
            Medium = __instance.mediumGeoDrops,
            Large = __instance.largeGeoDrops,
            LargeSmooth = __instance.largeSmoothGeoDrops
        };
    }

    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.StealCurrency))]
    [HarmonyPostfix]
    private static void RestoreInitialRosaries(HealthManager __instance, InitialRosaries __state)
    {
        if (!_genExtraRosaries.Value)
            return;
        __instance.smallGeoDrops = __state.Small;
        __instance.mediumGeoDrops = __state.Medium;
        __instance.largeGeoDrops = __state.Large;
        __instance.largeSmoothGeoDrops = __state.LargeSmooth;
    }

    [HarmonyPatch(typeof(HealthManager.StealLagHit), MethodType.Constructor, typeof(HealthManager), typeof(bool))]
    [HarmonyPostfix]
    private static void DoSameDamageAsNeedle(HealthManager.StealLagHit __instance)
    {
        __instance.NailDamageMultiplier = _damageMultiplier.Value;
    }

    private record InitialRosaries
    {
        public int Large;
        public int LargeSmooth;
        public int Medium;
        public int Small;
    }
}