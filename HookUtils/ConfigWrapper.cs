using BepInEx.Configuration;

namespace Rebalance.HookUtils;

public class ConfigWrapper(ConfigFile config)
{
    
    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string desc)
    {
        return config.Bind(section, $"{section} - {key}", defaultValue, desc);
    }
    
    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, ConfigDescription? desc = null)
    {
        return config.Bind(section, $"{section} - {key}", defaultValue, desc);
    }
}