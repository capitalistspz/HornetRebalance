using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;

namespace Rebalance;

[BepInAutoPlugin("io.github.capitalistspz.rebalance")]
[BepInDependency("org.silksong-modding.fsmutil")]
[BepInDependency("org.silksong-modding.assethelper")]
public partial class RebalancePlugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger = null!;
    private Harmony? _harmony;

    private void Awake()
    {
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        Assets.InitAll();
        HookAttributeRegistry.Register<DoDamageEnemiesHookAttribute>(DoDamageEnemiesHookPatch.HandleAttribute);
        HookAttributeRegistry.Register<FsmMutatorAttribute>(FsmMutatorPatch.HandleAttribute);
        
        HookAttributeRegistry.Apply();
    }

    private void Start()
    {
        _harmony = new Harmony(Id);
        _harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    private void OnEnable()
    {
        // First OnEnable occurs before Start
        _harmony?.PatchAll(Assembly.GetExecutingAssembly());
    }

    public void OnDisable()
    {
        _harmony?.UnpatchSelf();
    }
}