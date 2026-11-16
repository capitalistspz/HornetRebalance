using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HutongGames.PlayMaker;
using Rebalance.FsmUtils;
using Silksong.FsmUtil;

namespace Rebalance.HookUtils;

[HarmonyPatch]
public static class FsmMutatorPatch
{
    private const string MutationTagVarName = "Rebalance - Mutated"; 

    private static readonly Dictionary<(string, string), List<Action<Fsm>>> Mutators = [];
    
    public static void HandleAttribute(MethodInfo method, Attribute attribute)
    {
        var methodParams = method.GetParameters();
        var badMethod = methodParams.Length == 0 || methodParams[0].ParameterType != typeof(Fsm) ||
                        method.ReturnType != typeof(void);
        if (badMethod)
        {
            var mutatorName = $"{method.DeclaringType!.Name}.{method.Name}";
            RebalancePlugin.Logger.LogError($"Fsm mutator '{mutatorName}' has invalid signature");
            return;
        }

        var attr = (FsmMutatorAttribute)attribute;
        var mutator = (Action<Fsm>)Delegate.CreateDelegate(typeof(Action<Fsm>), method);
        if (Mutators.TryGetValue((attr.ObjectName, attr.FsmName), out var list))
        {
            list.Add(mutator);   
        }
        else
        {
            Mutators.Add((attr.ObjectName, attr.FsmName), [mutator]);
        }
    }
    
    [HarmonyPatch(typeof(PlayMakerFSM), nameof(PlayMakerFSM.OnEnable))]
    [HarmonyPostfix]
    public static void OnFsmStart(PlayMakerFSM __instance)
    {
        // A tag variable
        if (__instance.fsm.FindBoolVariable(MutationTagVarName) != null)
            return;

        if (!Mutators.TryGetValue((__instance.gameObject.name, __instance.FsmName), out var mutators)) 
            return;
        foreach (var mutator in mutators)
        {
            var mutatorName = $"{mutator.Method.DeclaringType!.Name}.{mutator.Method.Name}";
            var fsmName = $"{__instance.gameObject.name}: {__instance.FsmName}";
            try
            {
                mutator(__instance.fsm);
                RebalancePlugin.Logger.LogDebug(
                    $"Applied mutator '{mutatorName}' to {fsmName}");
            }
            catch (InvalidOperationException e)
            {
                RebalancePlugin.Logger.LogError($"Failed to apply mutator '{mutator}' to {fsmName}: {e.Message}");
            }
        }
        __instance.fsm.AddBoolVariable(MutationTagVarName);
    }

    
}