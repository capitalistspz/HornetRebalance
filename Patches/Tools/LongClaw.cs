using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class LongClaw
{
    private static ConfigEntry<bool> _needleStrikeApplicabilityFix = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        var usingRebalancedCrests = Chainloader.PluginInfos.ContainsKey("com.thenordicone.rebalancedcrests");
        _needleStrikeApplicabilityFix = config.Bind(
            "Long Claw",
            "Needle Strike Applicability Fix",
            !usingRebalancedCrests,
            "Makes long claw affect needle strikes. " +
            "Change requires reload " +
            "Note: Incorrectly affects Reaper's Crest in Nordic Mods' RebalancedCrests");
    }

    [HarmonyPatch(typeof(HeroController.ConfigGroup), nameof(HeroController.ConfigGroup.Setup))]
    [HarmonyPostfix]
    private static void AffectNeedleStrike(HeroController.ConfigGroup __instance)
    {
        // Looks like TeamCherry forgot something
        if (__instance.ChargeSlash && _needleStrikeApplicabilityFix.Value)
            __instance.ChargeSlash.AddComponentIfNotPresent<NailAttackBase>();
    }
}