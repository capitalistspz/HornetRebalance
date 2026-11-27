using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using TeamCherry.Localization;

namespace Rebalance.Lang;

// For handling custom tool descriptions
// Necessary because descriptions change when individual tool patches are toggled
[HarmonyPatch]
public static class DynamicLanguageHandler
{
    private const string ToolsSheetKey = "Tools";
    private static Dictionary<string, string> _customText = [];
    private static Dictionary<string, string> _vanillaText = [];
    private static readonly HashSet<string> UseVanilla = [];

    private static Dictionary<string, string> LoadLanguage(LanguageCode langCode)
    {
        using var file =
            new StreamReader(Path.Combine(RebalancePlugin.Directory, "dynamic_languages", $"{langCode}.json"));
        using var jsonReader = new JsonTextReader(file);
        var serializer = JsonSerializer.Create();
        return serializer.Deserialize<Dictionary<string, string>>(jsonReader)!;
    }

    [HarmonyPatch(typeof(Language), nameof(Language.DoSwitch))]
    [HarmonyPostfix]
    private static void OnSwitch(LanguageCode newLang)
    {
        var toolSheet = Language._currentEntrySheets.GetValueOrDefault(ToolsSheetKey);
        if (toolSheet == null)
        {
            RebalancePlugin.Logger.LogError($"LanguageHandler: Failed to get sheet '{ToolsSheetKey}'");

            var listString = "";
            var first = true;
            foreach (var sheet in Language._currentEntrySheets.Keys)
            {
                if (!first)
                    listString += ", ";
                first = false;
                listString += sheet;
            }

            RebalancePlugin.Logger.LogDebug($"Available sheets: [{listString}]");
            return;
        }

        _vanillaText = toolSheet
            .ToDictionary(entry => entry.Key, entry => entry.Value);

        try
        {
            try
            {
                _customText = LoadLanguage(newLang);
            }
            catch (FileNotFoundException)
            {
                RebalancePlugin.Logger.LogWarning(
                    $"No file found for language: {newLang}\nFalling back to {LanguageCode.EN}");
                _customText = LoadLanguage(LanguageCode.EN);
            }
            finally
            {
                // For maintaining overrides when language switches
                foreach (var (key, value) in _customText)
                {
                    if (UseVanilla.Contains(key))
                        continue;
                    toolSheet[key] = value;
                }
            }
        }
        catch (Exception e)
        {
            RebalancePlugin.Logger.LogError($"Failed to load custom text: {e}");
        }
    }

    public static void UseCustomString(string key, bool enable)
    {
        if (enable)
        {
            Language._currentEntrySheets[ToolsSheetKey][key] = _customText[key];
            UseVanilla.Remove(key);
        }
        else
        {
            Language._currentEntrySheets[ToolsSheetKey][key] = _vanillaText[key];
            UseVanilla.Add(key);
        }
    }
}