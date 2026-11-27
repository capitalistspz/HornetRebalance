using System;
using BepInEx.Configuration;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.FsmUtil;
using Silksong.FsmUtil.Actions;

namespace Rebalance.Patches.tools;

[Configurable(nameof(ConfigHandler))]
public static class Multibinder
{
    private static ConfigEntry<float> _bindTime = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        const float bindTime = (1.37f * 1.15f - 0.3f) / 2;
        _bindTime = config.Bind(
            "Multibinder", 
            "Bind Time", 
            bindTime, 
            "Time taken to bind. Vanilla value is 0.8");
    }

    [FsmMutator("Hero_Hornet(Clone)", "Bind")]
    public static void ChangeCooldown(Fsm fsm)
    {
        var multiBindState = fsm.MustGetState("Multi Bind");
        var actIndex = multiBindState.IndexFirstActionMatching(action =>
            action is SetFloatValue sfv && sfv.floatVariable.Name == "Bind Time");
        if (actIndex == -1)
            throw new Exception("Couldn't find SetFloatValue for Bind Time");
        multiBindState.ReplaceAction(actIndex, new DelegateAction<FsmStateAction>
        {
            Method = action =>
            {
                var bindTimeVar = action.fsm.GetFsmFloat("Bind Time");
                bindTimeVar.Value = _bindTime.Value;
            }
        });
    }
}