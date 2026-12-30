using BepInEx.Configuration;
using HutongGames.PlayMaker;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Silksong.AssetHelper.ManagedAssets;
using Silksong.FsmUtil;
using UnityEngine;

namespace Rebalance.Patches.tools;

// TODO: Needs testing
[Configurable(nameof(ConfigHandler))]
public static class ClawMirror
{
    private static ConfigEntry<bool> _clawMirrorsDoOnCraftBind = null!;
    private static ConfigEntry<bool> _clawMirrorDoOnCraftBind = null!;
    private static ConfigEntry<float> _clawMirrorsDamageScale = null!;
    private static ConfigEntry<float> _clawMirrorDamageScale = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _clawMirrorDamageScale =
            config.Bind("Claw Mirror",
                "Damage Multiplier",
                50.0f / 37.0f,
                "Damage multiplier added to vanilla damage"
            );

        _clawMirrorDoOnCraftBind = config.Bind(
            "Claw Mirror",
            "Trigger on Craft Bind",
            true,
            "Trigger by Architect's quick craft ability. " +
            "Change requires reload"
        );


        _clawMirrorsDamageScale = config.Bind(
            "Claw Mirrors",
            "Damage Multiplier",
            59.0f / 51.0f,
            "Damage multiplier added to vanilla damage"
        );

        _clawMirrorsDoOnCraftBind = config.Bind(
            "Claw Mirrors",
            "Trigger on Craft Bind",
            true,
            "Trigger by Architect's quick craft ability. " +
            "Change requires reload"
        );
    }

    [FsmMutator("Hero_Hornet(Clone)", "Bind")]
    public static void SupportCraftBind(Fsm fsm)
    {
        // Original
        // Quick Craft Burst -> End Bind
        // Modified
        // Quick Craft Burst -> Quick Craft Dazzle? -> End Bind
        
        var quickCraftBurstState = fsm.MustGetState("Quick Craft Burst");
        var endBindState = fsm.MustGetState("End Bind");

        var quickCraftDazzleState = fsm.AddState("Rebalance - Quick Craft Dazzle?");
        quickCraftDazzleState.AddTransition(FsmEvent.Finished.Name, endBindState.name);
        quickCraftBurstState.ChangeTransition(FsmEvent.Finished.Name, quickCraftDazzleState.Name);
        
        quickCraftDazzleState.AddMethod(() =>
        {
            ManagedAsset<GameObject>? obj = null;
            if (_clawMirrorDoOnCraftBind.Value &&
                ToolItemManager.GetToolByName("Dazzle Bind").IsEquipped)
                obj = Assets.HeroDazzleFlash;
            else if (_clawMirrorsDoOnCraftBind.Value &&
                     ToolItemManager.GetToolByName("Dazzle Bind Upgraded").IsEquipped)
                obj = Assets.HeroDazzleFlashUpgraded;
            else
                return;

            var flashObj = obj.InstantiateAsset();
            var pos = HeroController._instance.transform.position;
            flashObj.transform.SetPosition2D(pos.x, pos.y);
        });
    }

    [DoDamageEnemiesHook]
    public static void DamageAdjuster(DamageEnemies damager)
    {
        if (damager.RepresentingTool == null)
            return;
        switch (damager.RepresentingTool.name)
        {
            case "Dazzle Bind":
            {
                damager.tempDamageStack.AddMultiplier(_clawMirrorDamageScale.Value);
                var collider = damager.GetComponentInParent<CircleCollider2D>();
                collider.radius *= 1.23f;
                break;
            }
            case "Dazzle Bind Upgraded":
                damager.tempDamageStack.AddMultiplier(_clawMirrorsDamageScale.Value);
                break;
        }
    }
}