using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using Rebalance.HookUtils;
using Rebalance.Lang;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class DruidsEye
{
    private static ConfigEntry<bool> _druidsEyeGetOnKill = null!;
    private static ConfigEntry<int> _druidsEyePips = null!;

    private static ConfigEntry<bool> _druidsEyesGetOnKill = null!;
    private static ConfigEntry<int> _druidsEyesPips = null!;

    public static void ConfigHandler(ConfigFile config)
    {
        _druidsEyeGetOnKill = config.Bind(
            "Druids Eye",
            "Trigger on Kill",
            true);
        _druidsEyeGetOnKill.SettingChanged += (_, _) =>
            DynamicLanguageHandler.UseCustomString("MOSSCREEP_TOOL_1_DESC", _druidsEyeGetOnKill.Value);
        
        _druidsEyePips = config.Bind(
            "Druids Eye",
            "Pip Count", 
            3,
            "Number of green pips received on each activation"
            );
        
        _druidsEyesGetOnKill = config.Bind(
            "Druids Eyes",
            "Trigger on Kill",
            true, 
            "DRUIDS_EYES_TRIGGER_ON_KILL"
        );
        _druidsEyesGetOnKill.SettingChanged += (_, _) =>
            DynamicLanguageHandler.UseCustomString("MOSSCREEP_TOOL_2_DESC", _druidsEyesGetOnKill.Value);
        
        _druidsEyesPips = config.Bind(
            "Druids Eyes",
            "Pip Count", 
            4,
            "Number of green pips received on each activation"
        );
    }


    private static int GetDruidsEyePips()
    {
        return _druidsEyePips.Value;
    }

    private static int GetDruidsEyesPips()
    {
        return _druidsEyesPips.Value;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.DoMossToolHit))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> IncreaseMossPips(IEnumerable<CodeInstruction> instructions)
    {
        var mossToolFnCall = ExtendedAccessTools.LocalMethod(typeof(HeroController),
            nameof(HeroController.DoMossToolHit), "DoHitForMossTool");
        var druidsEyePipsGetter = AccessTools.DeclaredMethod(typeof(DruidsEye), nameof(GetDruidsEyePips));
        var druidsEyesPipsGetter = AccessTools.DeclaredMethod(typeof(DruidsEye), nameof(GetDruidsEyesPips));

        var match = new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Ldc_I4_1),
                new CodeMatch(OpCodes.Call, mossToolFnCall))
            .Set(OpCodes.Call, druidsEyePipsGetter)
            .MatchForward(false,
                new CodeMatch(OpCodes.Ldc_I4_2),
                new CodeMatch(OpCodes.Call, mossToolFnCall))
            .Set(OpCodes.Call, druidsEyesPipsGetter);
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