using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class MagmaBell
{
    private static ConfigEntry<ToolItemType> _toolType = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _toolType = config.Bind("Magma Bell", "Tool Type", ToolItemType.Yellow);
        _toolType.SettingChanged += (_, _) => Gameplay._instance.lavaBellTool.type = _toolType.Value;
    }

    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void BecomeYellow(Gameplay __instance)
    {
        __instance.lavaBellTool.type = _toolType.Value;
    }
}