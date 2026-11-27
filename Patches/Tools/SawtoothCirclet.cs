using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class SawtoothCirclet
{
    private static ConfigEntry<bool> _stopTriggeringBouncePods = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _stopTriggeringBouncePods = config.Bind("Sawtooth Circlet", "Stop Triggering Bounce Pods", true);
    }
    
    [HarmonyPatch(typeof(BouncePod), nameof(BouncePod.Hit))]
    [HarmonyPrefix]
    private static void StopTriggeringBouncePods(BouncePod __instance, HitInstance damageInstance,
        ref bool __runOriginal, ref IHitResponder.HitResponse __result)
    {
        if (_stopTriggeringBouncePods.Value && damageInstance.RepresentingTool == Gameplay.BrollySpikeTool)
        {
            __runOriginal = false;
            __result = IHitResponder.Response.None;
        }
    }

    [FsmMutator("Tool_brolly_spike_dj(Clone)", "brolly_spike_cooldown_check")]
    [FsmMutator("Tool_brolly_spike(Clone)", "brolly_spike_cooldown_check")]
    public static void ReduceSound(Fsm fsm)
    {
        var checkState = fsm.MustGetState("Check");

        var audioEventAction = checkState.GetFirstActionOfType<PlayAudioEvent>();
        audioEventAction?.volume = 0.5f;
    }
}