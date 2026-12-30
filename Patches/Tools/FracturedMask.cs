using BepInEx.Configuration;
using GlobalSettings;
using HutongGames.PlayMaker;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[Configurable(nameof(ConfigHandler))]
public static class FracturedMask
{
    private static ConfigEntry<bool> _restoreOnBind = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _restoreOnBind = config.Bind("Fractured Mask", "Restore Upon Bind", true);
    }

    [FsmMutator("Hero_Hornet(Clone)", "Bind")]
    public static void RestoreOnBind(Fsm fsm)
    {
        var endBindState = fsm.MustGetState("End Bind");
        endBindState.AddMethod(() =>
        {
            if (!_restoreOnBind.Value || !Gameplay.FracturedMaskTool.IsEquipped)
                return;
            Gameplay.FracturedMaskTool.ReloadSingle();
            // To make the fractured mask display in the HUD
            EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
        });
    }
}