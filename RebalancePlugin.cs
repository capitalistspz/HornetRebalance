using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Rebalance.FsmUtils;
using Rebalance.HookUtils;

namespace Rebalance;

[BepInAutoPlugin("io.github.capitalistspz.rebalance")]
[BepInDependency("org.silksong-modding.fsmutil")]
[BepInDependency("org.silksong-modding.assethelper")]
[BepInDependency("org.silksong-modding.modmenu")]
[BepInDependency("com.thenordicone.rebalancedcrests", BepInDependency.DependencyFlags.SoftDependency)]
public partial class RebalancePlugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger = null!;
    internal static string Directory;
    private Harmony? _harmony;

    private ConfigWrapper _configWrapper = null!;
    private void Awake()
    {
        Directory = Path.GetDirectoryName(Info.Location)!;
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");

        _configWrapper = new ConfigWrapper(Config);
        
        Assets.InitAll();
        HookAttributeRegistry.RegisterMethodAttribute<DoDamageEnemiesHookAttribute>(DoDamageEnemiesHookPatch
            .HandleAttribute);
        HookAttributeRegistry.RegisterMethodAttribute<FsmMutatorAttribute>(FsmMutatorPatch.HandleAttribute);
        
        HookAttributeRegistry.RegisterTypeAttribute<ConfigurableAttribute>((type, attr) =>
        {
            var methodName = (attr as ConfigurableAttribute)!.HandlerMethodName;
            var handler = type.GetMethod(methodName);
            if (handler == null || !handler.IsStatic ||
                handler.GetParameters().FirstOrDefault()?.ParameterType != typeof(ConfigWrapper))
            {
                Logger.LogError($"Couldn't find config handler for {type.FullName}. " +
                                $"Expected signature is 'public static void {methodName}(ConfigFile)'");
                return;
            }

            try
            {
                handler.Invoke(null, [_configWrapper]);
            }
            catch (Exception e)
            {
                Logger.LogError($"Failed to handle configuration for {type.FullName}: {e.Message}: {e.StackTrace}");
            }
        });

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