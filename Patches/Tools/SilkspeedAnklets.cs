using BepInEx.Configuration;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.HookUtils;
using Rebalance.Lang;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class SilkspeedAnklets
{
    private static ConfigEntry<bool> _removeSilkCost = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _removeSilkCost = config.Bind("Silkspeed Anklets", "Remove Silk Cost", true, "Change requires reload");
        _removeSilkCost.SettingChanged += (_, _) =>
            DynamicLanguageHandler.UseCustomString("SPRINTMASTER_DESC", _removeSilkCost.Value);
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
    [HarmonyPostfix]
    private static void RemoveSilkCost(HeroController __instance)
    {
        if (!_removeSilkCost.Value)
            return;
        var silkUsageFsm = __instance.gameObject.LocateMyFSM("Sprint Silk Usage");

        if (silkUsageFsm == null)
        {
            RebalancePlugin.Logger.LogError("Failed to find silk usage FSM");
            return;
        }

        var idleState = silkUsageFsm.MustGetState("Idle");

        var startUsageTransition = idleState.GetTransition("START SILK USAGE");
        if (startUsageTransition == null)
        {
            RebalancePlugin.Logger.LogInfo("Failed to find Sprint Silk Usage FSM 'START SILK USAGE' transition");
            return;
        }

        var stopFreeUsageState = silkUsageFsm.AddState("Rebalance - STOP FREE SILK USAGE");
        stopFreeUsageState.AddAction(new SetFsmBool
        {
            gameObject = new FsmOwnerDefault { gameObject = __instance.gameObject },
            fsmName = "Sprint",
            variableName = "Sprintmaster Active",
            setValue = false,
            everyFrame = false
        });
        stopFreeUsageState.AddTransition("FINISHED", idleState.name);


        var freeUsageState = silkUsageFsm.AddState("Rebalance - FREE SILK USAGE");
        freeUsageState.AddTransition("STOP SILK USAGE", stopFreeUsageState.name);

        var startFreeUsageState = silkUsageFsm.AddState("Rebalance - START FREE SILK USAGE");
        startFreeUsageState.AddAction(new SetFsmBool
        {
            gameObject = new FsmOwnerDefault { gameObject = __instance.gameObject },
            fsmName = "Sprint",
            variableName = "Sprintmaster Active",
            setValue = true,
            everyFrame = false
        });
        startFreeUsageState.AddTransition("FINISHED", freeUsageState.name);

        startUsageTransition.ToFsmState = startFreeUsageState;
    }
}