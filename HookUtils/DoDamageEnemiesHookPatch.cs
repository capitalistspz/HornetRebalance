using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Rebalance.HookUtils;

[HarmonyPatch]
public static class DoDamageEnemiesHookPatch
{
    private static readonly List<Action<DamageEnemies>> Hooks = [];

    public static void HandleAttribute(MethodInfo method, Attribute attribute)
    {
        var methodParams = method.GetParameters();
        var badMethod = methodParams.Length != 1 || methodParams[0].ParameterType != typeof(DamageEnemies) ||
                        method.ReturnType != typeof(void);
        if (badMethod)
        {
            var methodName = $"{method.DeclaringType!.Name}.{method.Name}";
            RebalancePlugin.Logger.LogError($"Damage enemies hook '{methodName}' has invalid signature");
            return;
        }
        Hooks.Add((Action<DamageEnemies>)Delegate.CreateDelegate(typeof(Action<DamageEnemies>), method));
    }
    
    private static void RunPostStackMutators(DamageEnemies damageEnemies)
    {
        Hooks.ForEach(hook => hook(damageEnemies));
    }

    [HarmonyPatch(typeof(DamageEnemies), nameof(DamageEnemies.DoDamage), typeof(GameObject), typeof(bool))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> InsertMutatorsAfterDamageStack(
        IEnumerable<CodeInstruction> instructions)
    {
        var setupNewStack = AccessTools.Method(typeof(DamageStack), nameof(DamageStack.SetupNew));
        var postStackMutators = AccessTools.Method(typeof(DoDamageEnemiesHookPatch), nameof(RunPostStackMutators));

        // this.tempDamageStack.SetupNew(...)
        // RunPostStackMutators(this) <----- Inserted

        var match = new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, setupNewStack))
            .Repeat(cm =>
                cm.Advance(1)
                    .InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Call, postStackMutators)));

        return match.InstructionEnumeration();
    }
}