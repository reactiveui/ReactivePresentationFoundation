// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies genuine diagnostic payload behavior and public shape.</summary>
public sealed class VisualTreeChangeEventArgsTests
{
    /// <summary>The canonical number of payload properties and constructor parameters.</summary>
    private const int PayloadCount = 4;

    /// <summary>The number of public declared getter methods.</summary>
    private const int GetterCount = PayloadCount;

    /// <summary>Checks constructor assignments and permits null references.</summary>
    /// <param name="nullParent">Whether the parent is null.</param>
    /// <param name="nullChild">Whether the child is null.</param>
    /// <param name="index">The child's arbitrary index.</param>
    /// <param name="kind">The change kind, including undefined values.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, 0, 0)]
    [Arguments(false, true, -1, 1)]
    [Arguments(true, false, int.MinValue, -1)]
    [Arguments(true, true, int.MaxValue, int.MaxValue)]
    public async Task PreservesReferencesAndNulls(bool nullParent, bool nullChild, int index, int kind)
    {
        DependencyObject? parent = nullParent ? null : new DependencyObject();
        DependencyObject? child = nullChild ? null : new DependencyObject();
        var value = new VisualTreeChangeEventArgs(parent!, child!, index, (VisualTreeChangeType)kind);
        await Assert.That(value.Parent).IsSameReferenceAs(parent);
        await Assert.That(value.Child).IsSameReferenceAs(child);
        await Assert.That(value.ChildIndex).IsEqualTo(index);
        await Assert.That((int)value.ChangeType).IsEqualTo(kind);
    }

    /// <summary>Checks direct value storage and every private setter/getter pair.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateSettersPreserveAssignedValues()
    {
        var value = new VisualTreeChangeEventArgs(new DependencyObject(), new DependencyObject(), 0, VisualTreeChangeType.Add);
        object?[] replacements = [new DependencyObject(), new DependencyObject(), int.MaxValue, VisualTreeChangeType.Remove];
        string[] propertyNames =
        [
            nameof(VisualTreeChangeEventArgs.Parent),
            nameof(VisualTreeChangeEventArgs.Child),
            nameof(VisualTreeChangeEventArgs.ChildIndex),
            nameof(VisualTreeChangeEventArgs.ChangeType),
        ];
        for (var index = 0; index < propertyNames.Length; index++)
        {
            var property = typeof(VisualTreeChangeEventArgs).GetProperty(propertyNames[index])!;
            _ = property.GetSetMethod(true)!.Invoke(value, [replacements[index]]);
            await Assert.That(property.GetValue(value)).IsEqualTo(replacements[index]);
            if (!property.PropertyType.IsValueType)
            {
                await Assert.That(property.GetValue(value)).IsSameReferenceAs(replacements[index]);
                _ = property.GetSetMethod(true)!.Invoke(value, [null]);
                await Assert.That(property.GetValue(value)).IsNull();
            }
        }
    }

    /// <summary>Checks owners, exact declared public members, parameters and oblivious references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check covers all related metadata.")]
    public async Task MatchesGenuineShape()
    {
        var type = typeof(VisualTreeChangeEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Diagnostics.VisualTreeChangeEventArgs");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        EventArgs assignable = (VisualTreeChangeEventArgs)GetConstructor().Invoke([null, null, 0, VisualTreeChangeType.Add]);
        await Assert.That(assignable).IsNotNull();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPublic).IsTrue();
        var parameters = constructors[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(PayloadCount);
        string[] parameterNames = ["parent", "child", "childIndex", "changeType"];
        Type[] propertyTypes = [typeof(DependencyObject), typeof(DependencyObject), typeof(int), typeof(VisualTreeChangeType)];
        var nullability = new NullabilityInfoContext();
        for (var index = 0; index < parameters.Length; index++)
        {
            await Assert.That(parameters[index].Name).IsEqualTo(parameterNames[index]);
            await Assert.That(parameters[index].ParameterType).IsEqualTo(propertyTypes[index]);
            await Assert.That(parameters[index].IsOptional).IsFalse();
            await Assert.That(parameters[index].HasDefaultValue).IsFalse();
            await Assert.That(parameters[index].IsOut).IsFalse();
            await Assert.That(parameters[index].IsDefined(typeof(ParamArrayAttribute), false)).IsFalse();
            if (!parameters[index].ParameterType.IsValueType)
            {
                await Assert.That(nullability.Create(parameters[index]).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.GetFields(declaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(declaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(declaredPublic).Length).IsEqualTo(GetterCount);
        var properties = type.GetProperties(declaredPublic);
        await Assert.That(properties.Length).IsEqualTo(PayloadCount);
        string[] propertyNames =
        [
            nameof(VisualTreeChangeEventArgs.Parent),
            nameof(VisualTreeChangeEventArgs.Child),
            nameof(VisualTreeChangeEventArgs.ChildIndex),
            nameof(VisualTreeChangeEventArgs.ChangeType),
        ];
        for (var index = 0; index < propertyNames.Length; index++)
        {
            var property = type.GetProperty(propertyNames[index], declaredPublic)!;
            await Assert.That(property.PropertyType).IsEqualTo(propertyTypes[index]);
            await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
            await Assert.That(property.GetMethod!.IsPublic).IsTrue();
            await Assert.That(property.GetMethod.IsStatic).IsFalse();
            await Assert.That(property.GetMethod.IsVirtual).IsFalse();
            await Assert.That(property.GetSetMethod()).IsNull();
            await Assert.That(property.GetSetMethod(true)!.IsPrivate).IsTrue();
            if (!property.PropertyType.IsValueType)
            {
                await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Finds the genuine source constructor rather than the REF placeholder.</summary>
    /// <returns>The constructor with its source parameter types.</returns>
    private static ConstructorInfo GetConstructor() =>
        typeof(VisualTreeChangeEventArgs).GetConstructor(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(DependencyObject), typeof(DependencyObject), typeof(int), typeof(VisualTreeChangeType)],
            null)!;
}
