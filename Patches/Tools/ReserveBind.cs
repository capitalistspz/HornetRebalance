using BepInEx.Configuration;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Rebalance.FSMActions;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Rebalance.Lang;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[Configurable(nameof(ConfigHandler))]
public static class ReserveBind
{
    private static ConfigEntry<float> _activationSpeed = null!;
    private static ConfigEntry<bool> _removeFreezeFrame = null!;
    private static ConfigEntry<bool> _restoreOnFullHealthBind = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _activationSpeed = config.Bind(
            "Reserve Bind", 
            "Activation Speed Multiplier", 
            5.0f, 
            "Vanilla value is 1.0. Change requires reload");
        
        _removeFreezeFrame = config.Bind(
            "Reserve Bind", 
            "Remove Activation Freeze Frame", 
            true, 
            "Change requires reload");
        
        _restoreOnFullHealthBind = config.Bind(
            "Reserve Bind", 
            "Restorable", 
            true, 
            "Restored after binding whilst at full health");
        _restoreOnFullHealthBind.SettingChanged += (_, _) =>
        {
            DynamicLanguageHandler.UseCustomString("RESERVE_BIND_DESC", _restoreOnFullHealthBind.Value);
        };
    }
    
    private const string StartHealthVarName = "Rebalance - Starting Health";
    

    [FsmMutator("Hero_Hornet(Clone)", "Bind")]
    public static void ReduceChargeTimeAndMakeRestorable(Fsm fsm)
    {
        var canBindState = fsm.MustGetState("Can Bind?");

        var endBindState = fsm.MustGetState("End Bind");

        var reserveBindChargeState = fsm.MustGetState("Reserve Bind Charge");

        var reserveBindBurst = fsm.MustGetState("Reserve Bind Burst");

        if (_removeFreezeFrame.Value) 
            reserveBindBurst.RemoveFirstActionOfType<FreezeMoment>();

        #region "Reduce Reserve Bind Delay"

        reserveBindChargeState.ReplaceFirstActionOfType<Tk2dPlayAnimationWithEvents>(
            new Tk2dPlayAnimationWithEventsAtRate
            {
                gameObject = new FsmOwnerDefault(),
                clipName = fsm.GetFsmString("Play Anim"),
                animationCompleteEvent = FsmEvent.Finished,
                playRate = _activationSpeed.Value
            });


        reserveBindBurst.ReplaceFirstActionOfType<Tk2dPlayAnimationWithEvents>(
            new Tk2dPlayAnimationWithEventsAtRate
            {
                gameObject = new FsmOwnerDefault(),
                clipName = fsm.GetFsmString("Play Anim"),
                animationCompleteEvent = FsmEvent.Finished,
                playRate = _activationSpeed.Value
            });

        #endregion

        #region "Restore on Bind"

        var startingHealthVar = fsm.AddIntVariable(StartHealthVarName);
        canBindState.InsertAction(0, new GetPlayerDataInt
        {
            intName = "health",
            storeValue = startingHealthVar
        });

        endBindState.AddMethod(action =>
        {
            if (!_restoreOnFullHealthBind.Value)
                return;
            if (startingHealthVar.IsNone)
                return;
            if (startingHealthVar.Value < PlayerData.instance.CurrentMaxHealth)
                return;

            // Don't want reserve bind to produce another reserve bind
            var usedReserveBind = action.fsm.GetFsmBool("Used Reserve Bind");
            if (!NamedVariable.IsNullOrNone(usedReserveBind) && usedReserveBind.Value)
                return;
            var reserveBindTool = ToolItemManager.GetToolByName("Reserve Bind");
            if (reserveBindTool != null)
            {
                reserveBindTool.ReloadSingle();
                // To make the reserve bind display in the HUD
                EventRegister.SendEvent(EventRegisterEvents.EquipsChangedEvent);
            }
        });

        #endregion
    }
}