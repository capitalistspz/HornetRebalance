using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.FSMActions;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Rebalance.Lang;
using Silksong.FsmUtil;
using Silksong.FsmUtil.Actions;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class QuickSling
{
    private static ConfigEntry<float> _useTimeMultiplier = null!;
    private static ConfigEntry<bool> _consumeDupedTool = null!;
    private static ConfigEntry<float> _dupedToolDamageMultiplier = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _useTimeMultiplier = config.Bind("Quick Sling", "Use Time Multiplier", 0.5f,
            "For tools that are not duplicated: Affects time it takes to activate the tool or take a shot");
        _useTimeMultiplier.SettingChanged += (_, _) =>
        {
            DynamicLanguageHandler.UseCustomString("QUICK_SLING_DESC", _useTimeMultiplier.Value < 1);
        };

        _consumeDupedTool = config.Bind("Quick Sling", "Consumed Duplicate Tool", false);
        
        _dupedToolDamageMultiplier = config.Bind("Quick Sling", "Duplicated Tool Damage Multiplier", 0.7f,
            "Affects damage dealt by duplicate tools");
    }
    
    private static readonly HashSet<string> DefaultUnaffectedToolNames =
    [
        "WebShot Forge", "WebShot Architect", "WebShot Weaver",
        "Flea Brew", "Lifeblood Syringe", "Silk Snare"
    ];

    private static void DidUseAttackToolAlt(HeroController instance, ToolItemsData.Data data, bool isAutoThrow)
    {
        if (!_consumeDupedTool.Value && isAutoThrow && Gameplay.QuickSlingTool.IsEquipped)
            return;
        instance.DidUseAttackTool(data);
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.ThrowTool))]
    private static IEnumerable<CodeInstruction> DontConsumeExtra(IEnumerable<CodeInstruction> instructions)
    {
        var matcher = new CodeMatcher(instructions);

        var targetFn = AccessTools.Method(
            typeof(HeroController),
            nameof(HeroController.DidUseAttackTool));

        var replacementFn = AccessTools.Method(
            typeof(QuickSling),
            nameof(DidUseAttackToolAlt));

        matcher.MatchForward(false,
                new CodeMatch(OpCodes.Call, targetFn))
            .Repeat(m =>
            {
                m.SetInstructionAndAdvance(new CodeInstruction(OpCodes.Ldarg_1));
                m.InsertAndAdvance(new CodeInstruction(OpCodes.Call, replacementFn));
            });

        return matcher.InstructionEnumeration();
    }

    [DoDamageEnemiesHook]
    public static void ReduceDamage(DamageEnemies damageEnemies)
    {
        var tool = damageEnemies.RepresentingTool;
        if (tool == null)
            return;
        if (tool.Type != ToolItemType.Red)
            return;
        if (!Gameplay.QuickSlingTool.IsEquipped)
            return;
        if (DefaultUnaffectedToolNames.Contains(tool.name))
            return;
        damageEnemies.tempDamageStack.AddMultiplier(_dupedToolDamageMultiplier.Value);
    }

    [FsmMutator("Hero_Hornet(Clone)", "Tool Attacks")]
    public static void ShootFaster(Fsm fsm)
    {
        var shootState = fsm.MustGetState("Shoot Loop");
        var webshotAFireState = fsm.MustGetState("WebShot A Fire");
        var cooldownState = fsm.MustGetState("Cooldown");
        
        // Rosary Cannon
        shootState.ReplaceFirstActionOfType<Wait>(new FuncWait
        {
            determiner = () =>
            {
                var time = 0.1f;
                if (Gameplay.QuickSlingTool.IsEquipped)
                    time *= _useTimeMultiplier.Value;
                return time;
            },
            finishEvent = FsmEvent.Finished,
            realTime = false
        });

        // Silkshot (Architect)
        webshotAFireState.ReplaceFirstActionOfType<Wait>(new FuncWait
        {
            determiner = () =>
            {
                var time = 0.1f;
                if (Gameplay.QuickSlingTool.IsEquipped)
                    time *= _useTimeMultiplier.Value;
                return time;
            },
            finishEvent = FsmEvent.Finished,
            realTime = false
        });

        cooldownState.ReplaceFirstActionOfType<HeroControllerMethods>(
            new LambdaAction
            {
                Method = () =>
                {
                    var hero = HeroController.instance;
                    if (hero == null)
                        return;
                    var tool = hero.willThrowTool;
                    var cooldown = 0.1f;

                    if (Gameplay.QuickSlingTool.IsEquipped && tool != null &&
                        DefaultUnaffectedToolNames.Contains(tool.name))
                        cooldown *= _useTimeMultiplier.Value;
                    
                    hero.SetToolCooldown(cooldown);
                },
            });
    }
}