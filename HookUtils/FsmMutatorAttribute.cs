using System;
using JetBrains.Annotations;

namespace Rebalance.FsmUtils;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
[MeansImplicitUse]
public class FsmMutatorAttribute(string objectName, string fsmName) : Attribute
{
    public string ObjectName { get; } = objectName;
    public string FsmName { get; } = fsmName;
}