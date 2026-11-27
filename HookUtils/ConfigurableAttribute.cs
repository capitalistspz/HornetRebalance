using System;

namespace Rebalance.HookUtils;

[AttributeUsage(AttributeTargets.Class)]
public class ConfigurableAttribute(string handlerMethodName) : Attribute
{
    public string HandlerMethodName => handlerMethodName;
}