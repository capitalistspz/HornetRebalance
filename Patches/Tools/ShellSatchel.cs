using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class ShellSatchel
{
    private static ConfigEntry<int> _toolReplenishmentPeriod = null!;
    private static ConfigEntry<int> _toolIncrease = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _toolReplenishmentPeriod = config.Bind("Shell Satchel", "Regain Frequency", 4,
            "Number of tools used before one is regained. Set to 0 to disable");
        
        _toolIncrease = config.Bind("Shell Satchel", "Additional Tools Multiplier", 0, 
            "Multiplier (applied to base tool count) for extra tools. Vanilla is 0.25");
        _toolIncrease.SettingChanged += (_, _) =>
        {
            if (Gameplay._instance)
                Gameplay._instance.shellSatchelToolIncrease = _toolIncrease.Value;
        };
    }
    

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void SetBonusTools(Gameplay __instance)
    {
        __instance.shellSatchelToolIncrease = 0;
    }

    [HarmonyPatch(typeof(ToolItemLimiter), nameof(ToolItemLimiter.ReportToolUsed))]
    [HarmonyPostfix]
    private static void ReplenishUsage(ToolItem thrownTool)
    {
        if (_toolReplenishmentPeriod.Value == 0)
            return;
        if (ToolItemLimiter._lastThrowNum % _toolReplenishmentPeriod.Value != 0)
            return;
        if (Gameplay.ShellSatchelTool.IsEquippedHud)
            thrownTool.CollectFree(1);
    }
}