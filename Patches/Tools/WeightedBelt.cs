using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class WeightedBelt
{
    private static ConfigEntry<int> _recoilAmount = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _recoilAmount = config.Bind("Weighted Belt", "Attack Recoil Amount", 0, "Vanilla is 4");
        _recoilAmount.SettingChanged += (_, _) =>
        {
            if (Gameplay._instance)
                Gameplay._instance.weightedAnkletRecoilSteps = _recoilAmount.Value;
        };
    }

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void Postfix(Gameplay __instance)
    {
        __instance.weightedAnkletRecoilSteps = _recoilAmount.Value;
    }
}