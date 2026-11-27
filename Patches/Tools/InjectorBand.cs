using BepInEx.Configuration;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.FSMActions;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;


[Configurable(nameof(ConfigHandler))]
public static class InjectorBand
{
    private static ConfigEntry<float> _bindTimeMultiplier = null!;
    private static ConfigEntry<bool> _applyToQuickCraft = null!;
    public static void ConfigHandler(ConfigFile config)
    {
        _bindTimeMultiplier = config.Bind(
            "Injector Band", 
            "Bind Time Multiplier", 
            0.5f,
            new ConfigDescription("", new AcceptableValueRange<float>(0.01f, 2f))
            );
        _applyToQuickCraft = config.Bind(
            "Injector Band", 
            "Apply to Quick Craft", 
            true,
            "Affect Architect's quick craft ability. " +
            "Change requires reload"
            );

    }

    [FsmMutator("Hero_Hornet(Clone)", "Bind")]
    public static void ChangeCooldown(Fsm fsm)
    {
        const string rbMulVarName = "Rebalance - QB Mult";
        const string rbClipVarName = "Rebalance - QC Clip";
        const string rbRateVarName = "Rebalance - QC Rate";
        
        var quickBindState = fsm.MustGetState("Quick Bind?");
        var qbMulVar = fsm.AddFloatVariable(rbMulVarName);
        
        quickBindState.InsertMethod(0, () =>
        {
            qbMulVar.Value = _bindTimeMultiplier.Value;
        });

        var success = quickBindState.MutateFirstActionOfType<FloatMultiply>(action =>
        {
            if (action.floatVariable.Name == "Bind Time")
                action.multiplyBy = qbMulVar;
        });

        if (!success)
            RebalancePlugin.Logger.LogError("Couldn't set Injector Band bind time multiplier");

        if (!_applyToQuickCraft.Value)
            return;

        var quickCraftStartState = fsm.MustGetState("Quick Craft Start");

        var groundTestIndex = quickCraftStartState.IndexFirstActionMatching(action =>
        {
            if (action is BoolTest boolTest) return boolTest.boolVariable.Name == "On Ground";
            return false;
        });

        var clipVar = fsm.AddStringVariable(rbClipVarName);
        var rateVar = fsm.AddFloatVariable(rbRateVarName);

        var quickCraftStartQuickState = fsm.AddState("Rebalance - QC Start (Quick)");
        quickCraftStartQuickState.AddAction(new ConvertBoolToString
        {
            boolVariable = fsm.GetFsmBool("On Ground"),
            stringVariable = clipVar,
            trueString = "Quick Craft Ground",
            falseString = "Quick Craft Air"
        });
        
        quickCraftStartQuickState.AddMethod(_ =>
        {
            rateVar.Value = 1.0f / _bindTimeMultiplier.Value;
        });
        
        quickCraftStartQuickState.AddAction(new Tk2dPlayAnimationWithEventsAtRate
        {
            gameObject = new FsmOwnerDefault(),
            clipName = clipVar,
            animationTriggerEvent = FsmEvent.Finished,
            playRate = rateVar
        });
        quickCraftStartQuickState.AddAction(new DecelerateV2
        {
            gameObject = new FsmOwnerDefault(),
            deceleration = fsm.GetFsmFloat("Deceleration"),
            brakeOnExit = false
        });
        quickCraftStartQuickState.AddTransition(FsmEvent.Finished.Name, "Crafting Started");

        var quickEvent = quickCraftStartState.AddTransition("Rebalance - QC Quick", quickCraftStartQuickState.Name);

        quickCraftStartState.InsertAction(groundTestIndex, new BoolTest
        {
            boolVariable = fsm.GetFsmBool("Quick Binding"),
            isTrue = quickEvent
        });
    }
}