using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class WreathOfPurity
{
    private static ConfigEntry<ToolItemType> _toolType = null!;
    private static ConfigEntry<float> _timeToBreak = null!;
    private static ConfigEntry<float> _timePerEntry = null!;

    private static void UpdateValues()
    {
        var gameplay = Gameplay._instance;
        if (gameplay == null)
            return;
        gameplay.maggotCharm.type = _toolType.Value;
        gameplay.maggotCharmHealthLossTime = _timeToBreak.Value;
        gameplay.maggotCharmEnterWaterAddTime = _timePerEntry.Value;
    }
    
    public static void ConfigHandler(ConfigFile config)
    {
        _toolType = config.Bind("Wreath of Purity", "Tool Type", ToolItemType.Yellow);
        _toolType.SettingChanged += (_, _) => UpdateValues();
        _timeToBreak = config.Bind("Wreath of Purity", "Time to Damage", float.MaxValue, 
            "Time in muckmaggot water until the charm is damaged. Vanilla is 6");
        _timeToBreak.SettingChanged += (_, _) => UpdateValues();
        _timePerEntry = config.Bind("Wreath of Purity", "Time Per Entry", 0f,
            "Amount of time taken off the wreath each time water is entered. Vanilla is 0.5");
        _timePerEntry.SettingChanged += (_, _) => UpdateValues();

    }
    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void BecomeYellowAndLastForever(Gameplay __instance)
    {
        UpdateValues();
    }
}