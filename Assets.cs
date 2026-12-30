using HarmonyLib;
using Silksong.AssetHelper.ManagedAssets;
using UnityEngine;

namespace Rebalance;

[HarmonyPatch]
public static class Assets
{
    public static ManagedAsset<GameObject> MemoryCrystal { get; private set; } = null!;
    public static ManagedAsset<GameObject> HeroDazzleFlash { get; private set; } = null!;
    public static ManagedAsset<GameObject> HeroDazzleFlashUpgraded { get; private set; } = null!;

    public static void InitAll()
    {
        MemoryCrystal = ManagedAsset<GameObject>.FromNonSceneAsset(
            "Assets/Prefabs/Heroes/Tools/Revenge Crystal Hornet.prefab",
            "localpoolprefabs_assets_shared");
        
        HeroDazzleFlash = ManagedAsset<GameObject>.FromNonSceneAsset(
            "Assets/Prefabs/Heroes/Effects/hero_dazzle_flash.prefab",
            "localpoolprefabs_assets_shared"); 
        HeroDazzleFlashUpgraded = ManagedAsset<GameObject>.FromNonSceneAsset(
            "Assets/Prefabs/Heroes/Effects/hero_dazzle_flash_upgraded.prefab",
            "localpoolprefabs_assets_shared");
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.StartNewGame))]
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.ContinueGame))]
    [HarmonyPostfix]
    public static void LoadAssets()
    {
        MemoryCrystal.Load();
        HeroDazzleFlash.Load();
        HeroDazzleFlashUpgraded.Load();
    }

    [HarmonyPatch(typeof(QuitToMenu), nameof(QuitToMenu.Start))]
    [HarmonyPrefix]
    public static void UnloadAssets()
    {
        MemoryCrystal.Unload();
        HeroDazzleFlash.Unload();
        HeroDazzleFlash.Unload();
    }
}