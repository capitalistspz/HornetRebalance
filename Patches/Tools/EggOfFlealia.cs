using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;
using Rebalance.Lang;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class EggOfFlealia
{
    private const int RegularSilkCost = 4;
    private static ConfigEntry<int> _flealiaSilkCost = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _flealiaSilkCost = config.Bind(
            "Egg of Flealia",
            "Silk Cost", 
            3,
            "Vanilla is 4");
    }

    [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.SilkSkillCost), MethodType.Getter)]
    [HarmonyPrefix]
    private static void OverrideSilkCost(PlayerData __instance, ref int __result, ref bool __runOriginal)
    {
        // This patch is a little worrisome because a small enough getter could be inlined,
        // For now, it isn't
        __runOriginal = false;
        __result = Gameplay.FleaCharmTool.IsEquipped ? _flealiaSilkCost.Value : RegularSilkCost;
    }
}