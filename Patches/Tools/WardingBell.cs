using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.FSMActions;
using Rebalance.HookUtils;
using Rebalance.Lang;
using Silksong.FsmUtil;
using UnityEngine;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class WardingBell
{
    private static ConfigEntry<int> _silkRefundAmount = null!;

    public static void ConfigHandler(ConfigFile configFile)
    {
        _silkRefundAmount = configFile.Bind("Warding Bell", "Silk Refunded on Interrupt", 6);
        _silkRefundAmount.SettingChanged += (_, _) =>
        {
            DynamicLanguageHandler.UseCustomString("BELL_BIND_DESC", _silkRefundAmount.Value > 0);
        };
    }
    
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void RefundSilkOnBurst(HeroController __instance)
    {
        // Would use HeroController.bellBindFSM, but it's only valid during a bind
        var wardingBellEffectObject = __instance.gameObject.FindChildByPath("Tool Effects/Bell Bind");

        if (wardingBellEffectObject == null)
        {
            RebalancePlugin.Logger.LogError("Failed to find warding bell tool effect object");
            return;
        }

        wardingBellEffectObject.AddComponent<FsmComponent>();
    }

    [RequireComponent(typeof(PlayMakerFSM))]
    private class FsmComponent : MonoBehaviour
    {
        private bool _added;

        public void OnEnable()
        {
            if (_added)
                return;
            var wardingBellFsm = GetComponent<PlayMakerFSM>();
            var burstState = wardingBellFsm.GetState("Burst");
            if (burstState == null)
            {
                RebalancePlugin.Logger.LogError("Failed to get Warding Bell Burst state");
                return;
            }

            burstState.AddMethod(() => HeroController.instance.AddSilk(_silkRefundAmount.Value, false));
            _added = true;
        }
    }
}