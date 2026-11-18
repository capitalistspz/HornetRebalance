using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
public static class DruidsEye
{
    private const int DruidsEyePips = 3;
    private const int DruidsEyesPips = 4;

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.DoMossToolHit))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> IncreaseMossPips(IEnumerable<CodeInstruction> instructions)
    {
        var match = new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Ldc_I4_1),
                new CodeMatch(OpCodes.Call))
            .Set(OpCodes.Ldc_I4, DruidsEyePips)
            .MatchForward(false,
                new CodeMatch(OpCodes.Ldc_I4_2),
                new CodeMatch(OpCodes.Call))
            .Set(OpCodes.Ldc_I4, DruidsEyesPips);
        if (match.IsValid) 
            RebalancePlugin.Logger.LogInfo("Successfully patched Druid's Eye pip count");
        else
            RebalancePlugin.Logger.LogError("Failed to patch Druid's Eye pip count");
        return match.InstructionEnumeration();
    }

    [HarmonyPatch(typeof(EnemyDeathEffects), nameof(EnemyDeathEffects.RecordKillForJournal))]
    [HarmonyPrefix]
    private static void GetMossPipsOnEnemyKill(EnemyDeathEffects __instance)
    {
        var hm = __instance.GetComponent<HealthManager>();
        if (hm == null || !hm.WillAwardJournalKill)
            return;
        HeroController.instance.DoMossToolHit();
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.AddSilk), typeof(int), typeof(bool),
        typeof(SilkSpool.SilkAddSource), typeof(bool))]
    [HarmonyPostfix]
    private static void MossPipsLimitFix(HeroController __instance)
    {
        var cameras = GameCameras.SilentInstance;
        if (cameras == null)
            return;
        var spool = cameras.silkSpool;
        if (spool == null)
            return;
        if (spool.mossChunks == null)
            return;

        var overflow = __instance.playerData.silk + spool.mossChunks.Count - __instance.playerData.CurrentSilkMax;
        if (overflow <= 0) 
            return;
        
        var tracker = 0;
        if (Gameplay.MossCreep1Tool.IsEquipped)
            tracker = __instance.mossCreep1Hits;
        else if (Gameplay.MossCreep2Tool.IsEquipped)
            tracker = __instance.mossCreep2Hits;
        
        var count = __instance.playerData.CurrentSilkMax - __instance.playerData.silk;
        
        spool.CancelMossChunk();
        spool.SetMossState(tracker, count);
    }
}