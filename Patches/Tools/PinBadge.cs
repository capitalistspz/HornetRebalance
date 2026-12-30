using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.HookUtils;
using Rebalance.Lang;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class PinBadge
{
    private static ConfigEntry<float> _chargeTime = null!;
    private static ConfigEntry<float> _damageMultiplier = null!;

    public static void ConfigHandler(ConfigWrapper configFile)
    {
        const float chargeTime = 0.75f;
        const float damageMultiplier = 1.15f;

        _chargeTime = configFile.Bind(
            "Pin Badge",
            "Needle Strike Charge Time",
            chargeTime,
            "Vanilla is 0.75");
        _chargeTime.SettingChanged += (_, _) =>
        {
            var hero = HeroController.SilentInstance;
            if (hero)
                hero.NAIL_CHARGE_TIME_QUICK = _chargeTime.Value;
        };

        _damageMultiplier = configFile.Bind(
            "Pin Badge",
            "Damage Multiplier",
            damageMultiplier,
            "Damage multiplier applied on top of regular damage");
        _damageMultiplier.SettingChanged += (_, _) =>
            DynamicLanguageHandler.UseCustomString("PINSTRESS_DESC", _damageMultiplier.Value > 1);
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void SetNeedleStrikeTime(HeroController __instance)
    {
        __instance.NAIL_CHARGE_TIME_QUICK = _chargeTime.Value;
    }

    [DoDamageEnemiesHook]
    public static void IncreaseNeedleStrikeDamage(DamageEnemies damager)
    {
        var hero = HeroController.instance;
        if (!hero.NailChargeTimeQuickTool.IsEquipped)
            return;

        var currentSlash = hero.CurrentConfigGroup.ChargeSlash;
        if (!damager.gameObject.transform.IsChildOf(currentSlash.transform))
            return;

        damager.tempDamageStack.AddMultiplier(_damageMultiplier.Value);
    }
}