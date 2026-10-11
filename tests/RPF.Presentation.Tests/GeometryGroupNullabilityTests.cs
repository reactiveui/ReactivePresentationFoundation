// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks GeometryGroup's canonical nullable-oblivious reference declarations.</summary>
public sealed class GeometryGroupNullabilityTests
{
    /// <summary>Children, clones, dependency fields and the protected factory remain oblivious.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceMembersPreserveObliviousMetadata()
    {
        Type type = typeof(GeometryGroup);
        NullabilityInfoContext context = new();
        PropertyInfo children = type.GetProperty(nameof(GeometryGroup.Children))!;
        await Assert.That(context.Create(children).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(children).WriteState).IsEqualTo(NullabilityState.Unknown);
        foreach (string name in new[] { nameof(GeometryGroup.Clone), nameof(GeometryGroup.CloneCurrentValue) })
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)!;
            await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        foreach (string name in new[] { nameof(GeometryGroup.ChildrenProperty), nameof(GeometryGroup.FillRuleProperty) })
        {
            await Assert.That(context.Create(type.GetField(name)!).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        MethodInfo factory = type.GetMethod("CreateInstanceCore", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        await Assert.That(context.Create(factory.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Nullable-enabled application code can clear and clone Children without suppression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullableCallerClearsAndClonesChildren()
    {
        GeometryGroup group = new() { Children = null };
        GeometryGroup clone = group.Clone();
        await Assert.That(group.Children).IsNull();
        await Assert.That(clone.Children).IsNull();
        await Assert.That(clone.IsEmpty()).IsTrue();
    }
}
