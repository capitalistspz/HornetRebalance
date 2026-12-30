using BepInEx.Configuration;
using HarmonyLib;
using Rebalance.HookUtils;
using Rebalance.Lang;

namespace Rebalance.Patches.tools;

[HarmonyPatch]
[Configurable(nameof(ConfigHandler))]
public static class MagnetiteBrooch
{
    private static ConfigEntry<bool> _attractShards = null!;
    private static ConfigEntry<bool> _collectOnRoomExit = null!;

    public static void ConfigHandler(ConfigWrapper config)
    {
        _attractShards = config.Bind("Magnetite Brooch", "Attract Shards", true);
        _attractShards.SettingChanged +=
            (_, _) => DynamicLanguageHandler.UseCustomString("ROSARY_MAGNET_DESC", _attractShards.Value);
        _collectOnRoomExit = config.Bind("Magnetite Brooch", "Collect on room exit", true);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CurrencyObjectBase), nameof(CurrencyObjectBase.Awake))]
    private static void AttractShards(CurrencyObjectBase __instance)
    {
        if (__instance.CurrencyType == CurrencyType.Shard && _attractShards.Value)
            __instance.magnetTool = ToolItemManager.GetToolByName("Rosary Magnet");
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.LeaveScene))]
    private static void CollectOnLeave(HeroController __instance)
    {
        if (!_collectOnRoomExit.Value)
            return;
        foreach (var currencyObject in CurrencyObjectBase._currencyObjects.List)
            if (currencyObject.isActiveAndEnabled && currencyObject.isMoving)
                currencyObject.DoCollect();
    }
    //TODO: figure out how to prevent currency break in spikes when brooch is equipped
    // `CurrencyObjectBase.Break` and `CurrencyObjectBase.Disable(int)` are not called when landing in spikes
    // `CurrencyObjectBase.isBroken` is not set when landing in spikes
}