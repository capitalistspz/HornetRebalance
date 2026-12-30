using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;
using UnityEngine;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class AscendantsGrip
{
    private static ConfigEntry<float> _attackRangeMult = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _attackRangeMult = config.Bind("Ascendants Grip", "Attack Range Multiplier", 1.3f);
    }

    [HarmonyPatch(typeof(NailAttackBase), nameof(NailAttackBase.OnSlashStarting))]
    [HarmonyPostfix]
    private static void IncreaseAttackRange(NailAttackBase __instance)
    {
        if (__instance.hc.cState.wallClinging && Gameplay.WallClingTool.IsEquipped)
        {
            var existingScale = __instance.transform.localScale;
            __instance.transform.localScale = new Vector3(existingScale.x * _attackRangeMult.Value,
                existingScale.y * _attackRangeMult.Value, existingScale.z);
        }
    }
}