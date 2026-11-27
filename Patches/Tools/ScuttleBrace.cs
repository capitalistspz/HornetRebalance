using BepInEx.Configuration;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using Rebalance.FSMActions;
using Rebalance.HookUtils;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class ScuttleBrace
{
    private static ConfigEntry<bool> _applyInvincibility = null!;
    private static ConfigEntry<float> _invincibilityDuration = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _applyInvincibility = config.Bind("Scuttle Brace", "Replace Evasion with Invincibility", true,
            "Change requires reload");
        _invincibilityDuration = config.Bind("Scuttle Brace", "Invincibility Duration", 0.4f);
    }
    
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void MakeInvulnerable(HeroController __instance)
    {
        if (!_applyInvincibility.Value)
            return;
        var scuttleStartState = __instance.toolsFSM.MustGetState("Scuttle Start");

        scuttleStartState.RemoveFirstActionMatching(action =>
            action is SetHeroCState state && state.VariableName.Value == "evading");

        scuttleStartState.AddMethod(() =>
        {
            var instance = HeroController.instance;
            if (instance == null || _invincibilityDuration.Value < 0.0001f)
                return;
            instance.StartInvulnerable(_invincibilityDuration.Value);
        });
    }
}