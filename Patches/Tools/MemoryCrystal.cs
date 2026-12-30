using BepInEx.Configuration;
using HarmonyLib;
using HutongGames.PlayMaker;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;
using Rebalance.Lang;
using Silksong.AssetHelper.ManagedAssets;
using Silksong.FsmUtil;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class MemoryCrystal
{
    private static ConfigEntry<float> _damageMultiplier = null!;
    private static ConfigEntry<bool> _spawnOnChargeAttack = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _damageMultiplier = config.Bind(
            "Memory Crystal",
            "Damage Multiplier",
            50.0f / 34.0f,
            "Damage multiplier added to vanilla damage"
        );
        _spawnOnChargeAttack = config.Bind(
            "Memory Crystal",
            "Spawn on Charge Attack",
            true);
        _spawnOnChargeAttack.SettingChanged += (_, _) =>
            DynamicLanguageHandler.UseCustomString("REVENGE_CRYSTAL_DESC", _spawnOnChargeAttack.Value);
    }

    [DoDamageEnemiesHook]
    public static void AddMultiplier(DamageEnemies damager)
    {
        if (damager.RepresentingTool && damager.RepresentingTool.name == "Revenge Crystal")
            damager.tempDamageStack.AddMultiplier(_damageMultiplier.Value);
    }

    [FsmMutator("Hero_Hornet(Clone)", "Nail Arts")]
    public static void SpawnCrystalOnChargeAttack(Fsm fsm)
    {
        var anticTypeCheckState = fsm.MustGetState("Antic Type");
        anticTypeCheckState.InsertMethod(0, action =>
        {
            if (!_spawnOnChargeAttack.Value || !ToolItemManager.IsToolEquipped("Revenge Crystal"))
                return;
            Assets.MemoryCrystal.EnsureLoaded();
            var crystal = Assets.MemoryCrystal.InstantiateAsset();
            crystal.transform.position = action.fsm.GameObject.transform.position;
        });
    }
}