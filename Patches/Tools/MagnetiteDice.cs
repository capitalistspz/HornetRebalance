using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class MagnetiteDice
{
    private static ConfigEntry<bool> _enabled = null!;
    private static ConfigEntry<int> _hitCount = null!;

    private static int _hitCounter;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _enabled = config.Bind("Magnetite Dice", "Use Hit Count", true,
            "Use player hit counter instead of the default (random chance increased by player hurt)");
        _hitCount = config.Bind("Magnetite Dice", "Hit count", 20,
            "Number of hits required to be dealt by the player before becoming invulnerable");
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.NailHitEnemy))]
    [HarmonyPostfix]
    private static void IncrementCounter()
    {
        _hitCounter += 1;
    }

    [HarmonyPatch(typeof(ToolItemManager), nameof(ToolItemManager.SendEquippedChangedEvent))]
    [HarmonyPostfix]
    private static void WatchToolEquips()
    {
        _hitCounter = 0;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.GetLuckyDiceShieldThreshold))]
    [HarmonyPostfix]
    private static void OverrideShieldThreshold(ref int __result)
    {
        if (!_enabled.Value)
            return;

        if (_hitCounter >= _hitCount.Value)
        {
            __result = 100;
            _hitCounter = 0;
        }
        else
        {
            __result = 0;
        }
    }
}