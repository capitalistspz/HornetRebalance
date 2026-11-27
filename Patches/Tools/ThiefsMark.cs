using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;
using TeamCherry.SharedUtils;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class ThiefsMark
{
    private static ConfigEntry<float> _geoSmallMult = null!;
    private static ConfigEntry<float> _geoMedMult = null!;
    private static ConfigEntry<float> _geoLargeMult = null!;
    
    private static ConfigEntry<float> _lossChanceMin = null!;
    private static ConfigEntry<float> _lossChanceMax = null!;
    
    private static ConfigEntry<int> _lossCapMin = null!;
    private static ConfigEntry<int> _lossCapMax = null!;

    private static void UpdateChances()
    {
        var gameplay = Gameplay._instance;
        if (gameplay == null)
            return;
        
        gameplay.thiefCharmGeoSmallIncrease = _geoSmallMult.Value;
        gameplay.thiefCharmGeoMedIncrease = _geoMedMult.Value;
        gameplay.thiefCharmGeoLargeIncrease = _geoLargeMult.Value;
        gameplay.thiefCharmGeoLoss = new MinMaxFloat(_lossChanceMin.Value, _lossChanceMax.Value);
        gameplay.thiefCharmGeoLossCap = new MinMaxInt(_lossCapMin.Value, _lossCapMax.Value);
    }
    
    public static void ConfigHandler(ConfigFile config)
    {
        const float dropMultiplier = 35.0f / 30.0f;
        
        _geoSmallMult = config.Bind("Thiefs Mark", "Rosary Drop Multiplier", dropMultiplier * 0.4f, 
            "Vanilla is 0.4");
        _geoSmallMult.SettingChanged += (_, _) => UpdateChances();
        
        _geoMedMult = config.Bind("Thiefs Mark", "Shell Rosary Drop Multiplier", dropMultiplier * 0.3f, 
            "Vanilla is 0.3");
        _geoMedMult.SettingChanged += (_, _) => UpdateChances();

        _geoLargeMult = config.Bind("Thiefs Mark", "Pearl Rosary Drop Multiplier", dropMultiplier * 0.2f, 
            "Vanilla is 0.2");
        _geoLargeMult.SettingChanged += (_, _) => UpdateChances();

        _lossChanceMin = config.Bind("Thiefs Mark", "Minumum Rosary Loss Chance", 0.02f, 
            "Vanilla is 0.03");
        _lossChanceMin.SettingChanged += (_, _) => UpdateChances();

        _lossChanceMax = config.Bind("Thiefs Mark", "Maximum Rosary Loss Chance", 0.02f,
            "Vanilla is 0.05");
        _lossChanceMax.SettingChanged += (_, _) => UpdateChances();

        _lossCapMin = config.Bind("Thiefs Mark", "Minimum Loss Cap", 10, 
            "Vanilla is 10");
        _lossCapMin.SettingChanged += (_, _) => UpdateChances();

        _lossCapMax = config.Bind("Thiefs Mark", "Maximum Loss Cap", 10,
            "Vanilla is 20");
        _lossCapMax.SettingChanged += (_, _) => UpdateChances();

    }
    
    [HarmonyPatch(typeof(Gameplay), nameof(Gameplay.Awake))]
    [HarmonyPostfix]
    private static void IncreaseDropsAndAdjustLossChance(Gameplay __instance)
    {
        UpdateChances();
    }
}