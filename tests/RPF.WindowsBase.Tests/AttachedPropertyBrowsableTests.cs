// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises canonical attached property browsability, cached type resolution and public metadata.</summary>
[NotInParallel]
public sealed class AttachedPropertyBrowsableTests
{
    /// <summary>Repeats each lookup to observe the cached path.</summary>
    private const int LookupRepeatCount = 2;

    /// <summary>Supplies an attached property for the internal browsing algorithm.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("BrowsableProbeValue", typeof(int), typeof(AttachedPropertyBrowsableTests));

    /// <summary>Marks an interface implemented by a dependency object.</summary>
    [SuppressMessage("Style", "SST1437", Justification = "The empty marker is an intentional negative control for unsupported interface-based browsing.")]
    private interface IMarker;

    /// <summary>The base policy intersects results while the type policy unions results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseAndTypePoliciesHaveCanonicalUnionSemantics()
    {
        var typed = new AttachedPropertyBrowsableForTypeAttribute(typeof(DependencyObject));
        await Assert.That(BaseUnionResults(typed)).IsFalse();
        var getter = typeof(AttachedPropertyBrowsableForTypeAttribute)
            .GetProperty("UnionResults", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!.GetGetMethod(nonPublic: true)!;
        await Assert.That((bool)InvokeInternal(getter, typed, null)!).IsTrue();
        await Assert.That(typed.TargetType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(ReferenceEquals(typed.TypeId, typed)).IsTrue();
        await Assert.That(Capture(static () => _ = new AttachedPropertyBrowsableForTypeAttribute(null)) is ArgumentNullException { ParamName: "targetType" }).IsTrue();
    }

    /// <summary>Attribute equality and hash identity depend only on the target type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The null equality argument deliberately verifies the production attribute's boundary behavior.")]
    public async Task EqualityAndTypeIdentityAreConsistent()
    {
        var item = new AttachedPropertyBrowsableForTypeAttribute(typeof(Owner));
        var same = new AttachedPropertyBrowsableForTypeAttribute(typeof(Owner));
        var different = new AttachedPropertyBrowsableForTypeAttribute(typeof(DerivedOwner));
        await Assert.That(item.Equals(item) && item.Equals(same) && same.Equals(item)).IsTrue();
        await Assert.That(!item.Equals(different) && !item.Equals(null) && !item.Equals(new()) && !item.Equals(new AttributeUsageAttribute(AttributeTargets.All))).IsTrue();
        await Assert.That(item!.GetHashCode()).IsEqualTo(typeof(Owner).GetHashCode());
        await Assert.That(item.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(!ReferenceEquals(item.TypeId, same.TypeId) && item.TypeId.Equals(same.TypeId)).IsTrue();
    }

    /// <summary>Both successful and unsuccessful instance matches reuse a resolved target descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityUsesInheritanceAndCachesResolvedDescriptors()
    {
        var item = new AttachedPropertyBrowsableForTypeAttribute(typeof(Owner));
        await Assert.That(IsChecked(item)).IsFalse();
        await Assert.That(CachedType(item) is null).IsTrue();
        for (var repeat = 0; repeat < LookupRepeatCount; repeat++)
        {
            await Assert.That(IsBrowsable(item, new Owner(), ValueProperty)).IsTrue();
            await Assert.That(IsBrowsable(item, new DerivedOwner(), ValueProperty)).IsTrue();
            await Assert.That(IsBrowsable(item, new(), ValueProperty)).IsFalse();
            await Assert.That(IsBrowsable(item, new OtherOwner(), ValueProperty)).IsFalse();
            await Assert.That(IsChecked(item) && ReferenceEquals(CachedType(item), DependencyObjectType.FromSystemType(typeof(Owner)))).IsTrue();
        }

        var firstMismatch = new AttachedPropertyBrowsableForTypeAttribute(typeof(DerivedOwner));
        await Assert.That(IsBrowsable(firstMismatch, new Owner(), ValueProperty)).IsFalse();
        await Assert.That(IsBrowsable(firstMismatch, new Owner(), ValueProperty)).IsFalse();
        await Assert.That(IsBrowsable(firstMismatch, new DerivedOwner(), ValueProperty)).IsTrue();
    }

    /// <summary>Unrelated classes, value types and interfaces are cached as non-browsable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedTargetTypesAreCachedWithoutInterfaceFallback()
    {
        foreach (var targetType in new[] { typeof(string), typeof(int), typeof(IMarker), typeof(object) })
        {
            var item = new AttachedPropertyBrowsableForTypeAttribute(targetType);
            await Assert.That(IsChecked(item)).IsFalse();
            for (var repeat = 0; repeat < LookupRepeatCount; repeat++)
            {
                await Assert.That(IsBrowsable(item, new MarkedOwner(), ValueProperty)).IsFalse();
                await Assert.That(IsChecked(item) && CachedType(item) is null).IsTrue();
            }
        }
    }

    /// <summary>Object validation precedes property validation and neither invalid input populates the type cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullInputsFailBeforeCachingOnBothFreshAndWarmInstances()
    {
        var item = new AttachedPropertyBrowsableForTypeAttribute(typeof(DependencyObject));
        await Assert.That(Capture(() => IsBrowsable(item, null, null)) is ArgumentNullException { ParamName: "d" }).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(item, null, ValueProperty)) is ArgumentNullException { ParamName: "d" }).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(item, new(), null)) is ArgumentNullException { ParamName: "dp" }).IsTrue();
        await Assert.That(!IsChecked(item) && CachedType(item) is null).IsTrue();
        await Assert.That(IsBrowsable(item, new(), ValueProperty)).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(item, null, ValueProperty)) is ArgumentNullException { ParamName: "d" }).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(item, new(), null)) is ArgumentNullException { ParamName: "dp" }).IsTrue();
        await Assert.That(IsChecked(item) && CachedType(item) is not null).IsTrue();
    }

    /// <summary>Public shape, constructor visibility, attribute usage and nullable metadata match canonical WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "Single verifies exact constructor and parameter cardinality as part of this public metadata boundary test.")]
    public async Task PublicMetadataMatchesCanonicalContract()
    {
        var baseType = typeof(AttachedPropertyBrowsableAttribute);
        var type = typeof(AttachedPropertyBrowsableForTypeAttribute);
        await Assert.That(baseType.IsAbstract && baseType.BaseType == typeof(Attribute) && type.IsSealed && type.BaseType == baseType).IsTrue();
        await Assert.That(baseType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single().IsFamily).IsTrue();
        await Assert.That(baseType.GetCustomAttribute<AttributeUsageAttribute>(inherit: false) is null).IsTrue();
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
        await Assert.That(usage.ValidOn == AttributeTargets.Method && usage.AllowMultiple && usage.Inherited).IsTrue();
        var context = new NullabilityInfoContext();
        await Assert.That(context.Create(type.GetProperty(nameof(AttachedPropertyBrowsableForTypeAttribute.TargetType))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetProperty(nameof(AttachedPropertyBrowsableForTypeAttribute.TypeId))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        var parameter = type.GetConstructors().Single().GetParameters().Single();
        await Assert.That(parameter.Name == "targetType" && context.Create(parameter).ReadState == NullabilityState.Unknown).IsTrue();
    }

    /// <summary>Inspects whether resolution was attempted, including cached failure.</summary>
    /// <param name="attribute">The attribute under test.</param>
    /// <returns>The checked flag.</returns>
    private static bool IsChecked(AttachedPropertyBrowsableForTypeAttribute attribute) =>
        (bool)typeof(AttachedPropertyBrowsableForTypeAttribute).GetField("_dTargetTypeChecked", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(attribute)!;

    /// <summary>Inspects the actual cached descriptor.</summary>
    /// <param name="attribute">The attribute under test.</param>
    /// <returns>The cached descriptor or null.</returns>
    private static DependencyObjectType? CachedType(AttachedPropertyBrowsableForTypeAttribute attribute) =>
        (DependencyObjectType?)typeof(AttachedPropertyBrowsableForTypeAttribute).GetField("_dTargetType", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(attribute);

    /// <summary>Captures an exception for exact argument-boundary checks.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Calls the actual internal browsability implementation without production friend access.</summary>
    /// <param name="attribute">The attribute under test.</param>
    /// <param name="target">The candidate dependency object.</param>
    /// <param name="property">The attached property.</param>
    /// <returns>The actual browsing result.</returns>
    private static bool IsBrowsable(AttachedPropertyBrowsableForTypeAttribute attribute, DependencyObject? target, DependencyProperty? property) =>
        (bool)InvokeInternal(
            typeof(AttachedPropertyBrowsableForTypeAttribute).GetMethod(nameof(IsBrowsable), BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!,
            attribute,
            [target, property])!;

    /// <summary>Preserves the production exception type and argument name across reflection invocation.</summary>
    /// <param name="method">The actual internal method.</param>
    /// <param name="attribute">The attribute instance.</param>
    /// <param name="arguments">The method arguments.</param>
    /// <returns>The invocation result.</returns>
    private static object? InvokeInternal(MethodInfo method, AttachedPropertyBrowsableForTypeAttribute attribute, object?[]? arguments)
    {
        try
        {
            return method.Invoke(attribute, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Executes the real base getter nonvirtually on a real concrete attribute.</summary>
    /// <param name="attribute">The concrete attribute under test.</param>
    /// <returns>The base aggregation policy.</returns>
    private static bool BaseUnionResults(AttachedPropertyBrowsableForTypeAttribute attribute)
    {
        var getter = typeof(AttachedPropertyBrowsableAttribute).GetProperty("UnionResults", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!.GetGetMethod(nonPublic: true)!;
        var method = new DynamicMethod("ReadBaseUnionResults", typeof(bool), [typeof(AttachedPropertyBrowsableForTypeAttribute)], typeof(AttachedPropertyBrowsableTests).Module, skipVisibility: true);
        var generator = method.GetILGenerator();
        generator.Emit(OpCodes.Ldarg_0);
        generator.Emit(OpCodes.Call, getter);
        generator.Emit(OpCodes.Ret);
        return ((Func<AttachedPropertyBrowsableForTypeAttribute, bool>)method.CreateDelegate(typeof(Func<AttachedPropertyBrowsableForTypeAttribute, bool>)))(attribute);
    }

    /// <summary>Supplies a browsable base type.</summary>
    private class Owner : DependencyObject;

    /// <summary>Supplies a browsable subtype.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Supplies an unrelated dependency object type.</summary>
    private sealed class OtherOwner : DependencyObject;

    /// <summary>Demonstrates that canonical browsing does not implement an interface fallback.</summary>
    private sealed class MarkedOwner : DependencyObject, IMarker;
}
