using System;
using JetBrains.Annotations;

namespace Rebalance.HookUtils;

//TODO: Apply this attribute to other places where DamageEnemies damage multipliers have to be adjusted
[AttributeUsage(AttributeTargets.Method)]
[MeansImplicitUse]
public class DoDamageEnemiesHookAttribute : Attribute;