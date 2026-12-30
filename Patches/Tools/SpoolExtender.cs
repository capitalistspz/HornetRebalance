using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class SpoolExtender
{
    private static ConfigEntry<bool> _bumpAddedSilk = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _bumpAddedSilk = config.Bind("Spool Extender", "Bump Added Silk", true,
            "Fill entire extended spool when any amount of silk enters it");
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.AddSilk),
        typeof(int), typeof(bool), typeof(SilkSpool.SilkAddSource), typeof(bool))]
    [HarmonyPrefix]
    private static void BumpAddedSilk(HeroController __instance, ref int amount)
    {
        if (_bumpAddedSilk.Value && Gameplay.SpoolExtenderTool.IsEquipped)
        {
            var amountIntoExtender = __instance.playerData.silk + amount - __instance.playerData.CurrentSilkMaxBasic;
            if (amountIntoExtender > 0) amount = Gameplay.SpoolExtenderSilk;
        }
    }
}