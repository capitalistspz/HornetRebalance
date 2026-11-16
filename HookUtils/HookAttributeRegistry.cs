using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Rebalance.HookUtils;

public static class HookAttributeRegistry
{
    private static readonly Dictionary<Type, Action<MethodInfo, Attribute>> AttributeHandlerLookup = [];
    
    public static void Register<TAttribute>(Action<MethodInfo, Attribute> handler) where TAttribute : Attribute
    {
        AttributeHandlerLookup.TryAdd(typeof(TAttribute), handler);
    }
    
    public static void Apply()
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var methodInfo in assembly.GetTypes().SelectMany(t => t.GetMethods()))
        {
            foreach (var attr in methodInfo.GetCustomAttributes())
            {
                var handler = AttributeHandlerLookup.GetValueOrDefault(attr.GetType());
                handler?.Invoke(methodInfo, attr);
            }

        }
    }
}