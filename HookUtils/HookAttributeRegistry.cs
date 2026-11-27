using System;
using System.Collections.Generic;
using System.Reflection;

namespace Rebalance.HookUtils;

public static class HookAttributeRegistry
{
    private static readonly Dictionary<Type, Action<MethodInfo, Attribute>> MethodAttributeHandlerLookup = [];
    private static readonly Dictionary<Type, Action<Type, Attribute>> TypeAttributeHandlerLookup = [];

    public static void RegisterMethodAttribute<TAttribute>(Action<MethodInfo, Attribute> handler)
        where TAttribute : Attribute
    {
        MethodAttributeHandlerLookup.TryAdd(typeof(TAttribute), handler);
    }

    public static void RegisterTypeAttribute<TAttribute>(Action<Type, Attribute> handler) where TAttribute : Attribute
    {
        TypeAttributeHandlerLookup.TryAdd(typeof(TAttribute), handler);
    }

    public static void Apply()
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var type in assembly.GetTypes())
        {
            foreach (var attr in type.GetCustomAttributes())
            {
                var handler = TypeAttributeHandlerLookup.GetValueOrDefault(attr.GetType());
                handler?.Invoke(type, attr);
            }

            foreach (var methodInfo in type.GetMethods())
            foreach (var attr in methodInfo.GetCustomAttributes())
            {
                var handler = MethodAttributeHandlerLookup.GetValueOrDefault(attr.GetType());
                handler?.Invoke(methodInfo, attr);
            }
        }
    }
}