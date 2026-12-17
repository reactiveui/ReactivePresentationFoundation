// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises attribute-presence attached property browsing and its public contract.</summary>
[NotInParallel]
public sealed class AttachedPropertyBrowsableWhenAttributePresentTests
{
    /// <summary>Supplies an attached property to the canonical internal predicate.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "AttributePresentProbeValue",
        typeof(int),
        typeof(AttachedPropertyBrowsableWhenAttributePresentTests));

    /// <summary>The constructor retains any nonnull type and rejects null with the canonical argument name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorRetainsTypeAndRejectsNull()
    {
        var attribute = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(BrowsableAttribute));
        var unrelatedType = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(string));

        await Assert.That(attribute.AttributeType).IsEqualTo(typeof(BrowsableAttribute));
        await Assert.That(unrelatedType.AttributeType).IsEqualTo(typeof(string));
        await Assert.That(Capture(static () => _ = new AttachedPropertyBrowsableWhenAttributePresentAttribute(null)) is ArgumentNullException { ParamName: "attributeType" }).IsTrue();
    }

    /// <summary>Equality, hashing and inherited attribute identity depend on the requested attribute type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Null and unrelated instances deliberately exercise the public equality boundary.")]
    public async Task EqualityHashingAndTypeIdentityMatchCanonicalBehavior()
    {
        var item = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(BrowsableAttribute));
        var same = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(BrowsableAttribute));
        var different = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(DescriptionAttribute));

        await Assert.That(item.Equals(item) && item.Equals(same) && same.Equals(item)).IsTrue();
        await Assert.That(!item.Equals(different) && !item.Equals(null) && !item.Equals(new())).IsTrue();
        await Assert.That(item!.GetHashCode()).IsEqualTo(typeof(BrowsableAttribute).GetHashCode());
        await Assert.That(item.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(
            ReferenceEquals(item.TypeId, same.TypeId)
            && Equals(item.TypeId, typeof(AttachedPropertyBrowsableWhenAttributePresentAttribute))).IsTrue();
    }

    /// <summary>Only a present nondefault attribute makes the attached property browsable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityDistinguishesMissingDefaultAndNondefaultAttributes()
    {
        var policy = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(ModeAttribute));

        await Assert.That(IsBrowsable(policy, new MissingModeOwner(), ValueProperty)).IsFalse();
        await Assert.That(IsBrowsable(policy, new DefaultModeOwner(), ValueProperty)).IsFalse();
        await Assert.That(IsBrowsable(policy, new ActiveModeOwner(), ValueProperty)).IsTrue();
        await Assert.That(IsBrowsable(policy, new DerivedActiveModeOwner(), ValueProperty)).IsTrue();
    }

    /// <summary>The predicate queries the target instance through TypeDescriptor, including instance-specific attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityUsesTheInstanceTypeDescriptor()
    {
        var owner = new MissingModeOwner();
        var policy = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(ModeAttribute));
        TypeDescriptionProvider provider = TypeDescriptor.AddAttributes(owner, new ModeAttribute(isActive: true));
        try
        {
            await Assert.That(IsBrowsable(policy, owner, ValueProperty)).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, owner);
        }

        await Assert.That(IsBrowsable(policy, owner, ValueProperty)).IsFalse();
    }

    /// <summary>Object validation precedes property validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullInputsFailInCanonicalOrder()
    {
        var policy = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(ModeAttribute));

        await Assert.That(Capture(() => IsBrowsable(policy, null, null)) is ArgumentNullException { ParamName: "d" }).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(policy, null, ValueProperty)) is ArgumentNullException { ParamName: "d" }).IsTrue();
        await Assert.That(Capture(() => IsBrowsable(policy, new MissingModeOwner(), null)) is ArgumentNullException { ParamName: "dp" }).IsTrue();
    }

    /// <summary>Public metadata, owner identity, private source shape and nullability match the pinned WPF contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "Single verifies exact constructor and parameter cardinality at this metadata boundary.")]
    [SuppressMessage("Maintainability", "SST1442", Justification = "Combined reflection predicates keep this exact metadata contract readable.")]
    public async Task MetadataMatchesPinnedWindowsBaseContract()
    {
        Type type = typeof(AttachedPropertyBrowsableWhenAttributePresentAttribute);
        Type baseType = typeof(AttachedPropertyBrowsableAttribute);
        AttributeUsageAttribute usage = type.GetCustomAttribute<AttributeUsageAttribute>(inherit: false)!;
        ConstructorInfo constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single();
        ParameterInfo parameter = constructor.GetParameters().Single();
        PropertyInfo property = type.GetProperty(
            nameof(AttachedPropertyBrowsableWhenAttributePresentAttribute.AttributeType),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        FieldInfo field = type.GetField("_attributeType", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        MethodInfo method = type.GetMethod(nameof(IsBrowsable), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        ParameterInfo equalsParameter = type
            .GetMethod(nameof(object.Equals), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!
            .GetParameters()
            .Single();
        var nullability = new NullabilityInfoContext();

        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("WindowsBase");
        await Assert.That(type.IsPublic && type.IsSealed && type.BaseType == baseType).IsTrue();
        await Assert.That(usage.ValidOn == AttributeTargets.Method && !usage.AllowMultiple && usage.Inherited).IsTrue();
        await Assert.That(parameter.Name == "attributeType" && parameter.ParameterType == typeof(Type)).IsTrue();
        await Assert.That(property.PropertyType == typeof(Type) && property.CanRead && !property.CanWrite).IsTrue();
        await Assert.That(field.FieldType == typeof(Type) && field.IsPrivate && !field.IsInitOnly).IsTrue();
        await Assert.That(method.ReturnType == typeof(bool) && method.IsAssembly && method.IsVirtual && !method.IsFinal).IsTrue();
        await Assert.That(method.GetParameters().Select(static item => (item.Name, item.ParameterType)).SequenceEqual([("d", typeof(DependencyObject)), ("dp", typeof(DependencyProperty))])).IsTrue();
        await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(equalsParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>With reflection discovery off, the predicate reads the attributes of registered types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityUsesRegisteredTypesWhenReflectionIsOff()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        var policy = new AttachedPropertyBrowsableWhenAttributePresentAttribute(typeof(ModeAttribute));
        TypeDescriptor.Refresh(typeof(RegisteredMissingModeOwner));
        TypeDescriptor.RegisterType<RegisteredMissingModeOwner>();
        TypeDescriptor.Refresh(typeof(RegisteredActiveModeOwner));
        TypeDescriptor.RegisterType<RegisteredActiveModeOwner>();
        var missing = new RegisteredMissingModeOwner();
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(IsBrowsable(policy, missing, ValueProperty)).IsFalse();
            await Assert.That(IsBrowsable(policy, new RegisteredActiveModeOwner(), ValueProperty)).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Captures an exception for exact boundary checks.</summary>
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

    /// <summary>Calls the actual internal predicate while preserving its exception identity.</summary>
    /// <param name="attribute">The policy under test.</param>
    /// <param name="target">The target dependency object.</param>
    /// <param name="property">The attached property.</param>
    /// <returns>The predicate result.</returns>
    private static bool IsBrowsable(AttachedPropertyBrowsableWhenAttributePresentAttribute attribute, DependencyObject? target, DependencyProperty? property)
    {
        MethodInfo method = typeof(AttachedPropertyBrowsableWhenAttributePresentAttribute).GetMethod(
            nameof(IsBrowsable),
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        try
        {
            return (bool)method.Invoke(attribute, [target, property])!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Has no mode attribute and is registered with the type descriptor.</summary>
    public sealed class RegisteredMissingModeOwner : DependencyObject;

    /// <summary>Has a nondefault mode attribute and is registered with the type descriptor.</summary>
    [Mode(isActive: true)]
    public sealed class RegisteredActiveModeOwner : DependencyObject;

    /// <summary>Supplies an attribute whose inactive value is its default.</summary>
    /// <param name="isActive">Whether the mode is active.</param>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    private sealed class ModeAttribute(bool isActive) : Attribute
    {
        /// <summary>Gets whether the mode is active.</summary>
        public bool IsActive { get; } = isActive;

        /// <inheritdoc/>
        public override bool IsDefaultAttribute() => !IsActive;
    }

    /// <summary>Has no mode attribute.</summary>
    private sealed class MissingModeOwner : DependencyObject;

    /// <summary>Has the default mode attribute.</summary>
    [Mode(isActive: false)]
    private sealed class DefaultModeOwner : DependencyObject;

    /// <summary>Has a nondefault mode attribute.</summary>
    [Mode(isActive: true)]
    private class ActiveModeOwner : DependencyObject;

    /// <summary>Inherits the nondefault mode attribute.</summary>
    private sealed class DerivedActiveModeOwner : ActiveModeOwner;
}
