// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks descriptors against the native WPF component-model contract.</summary>
[NotInParallel]
public sealed partial class DependencyPropertyDescriptorTests
{
    /// <summary>The metadata default.</summary>
    private const int Default = 1;

    /// <summary>The overridden metadata default.</summary>
    private const int DerivedDefault = 2;

    /// <summary>The attached metadata default.</summary>
    private const int AttachedDefault = 3;

    /// <summary>The first explicit value.</summary>
    private const int Input = 7;

    /// <summary>The independently assigned value.</summary>
    private const int Next = 8;

    /// <summary>The value after listener removal.</summary>
    private const int Final = 9;

    /// <summary>The design-time raw input.</summary>
    private const int DesignedInput = 4;

    /// <summary>The metadata-only coerced input.</summary>
    private const int MetadataResult = 5;

    /// <summary>The result of both designer and metadata coercion.</summary>
    private const int DesignerResult = 10;

    /// <summary>The CLR attribute category.</summary>
    private const string Group = "Group";

    /// <summary>The CLR attribute display name.</summary>
    private const string Shown = "Shown";

    /// <summary>Metadata initialization invalidates direct caches while CLR metadata and wrappers stay distinct.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectMetadataAndCacheFollowNativeIdentity()
    {
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
        await Assert.That(descriptor.DependencyProperty).IsSameReferenceAs(Owner.ValueProperty);
        await Assert.That(descriptor.ComponentType).IsEqualTo(typeof(Owner));
        await Assert.That(descriptor.Metadata.DefaultValue).IsEqualTo(Default);
        await Assert.That(descriptor.IsAttached).IsFalse();
        await Assert.That(descriptor.Category).IsEqualTo(Group);
        await Assert.That(descriptor.DisplayName).IsEqualTo(Shown);
        await Assert.That(descriptor.SupportsChangeEvents).IsTrue();
        var derived = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(DerivedOwner));
        await Assert.That(derived.ComponentType).IsEqualTo(typeof(DerivedOwner));
        await Assert.That(derived.Metadata.DefaultValue).IsEqualTo(DerivedDefault);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner))).IsSameReferenceAs(derived);
        var clr = TypeDescriptor.GetProperties(typeof(Owner))[nameof(Owner.Value)];
        var fromClr = DependencyPropertyDescriptor.FromProperty(clr);
        await Assert.That(fromClr.ComponentType).IsEqualTo(typeof(Owner));
        await Assert.That(fromClr.Equals(derived)).IsFalse();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(clr)).IsSameReferenceAs(fromClr);
        await Assert.That(descriptor.ToString()).IsEqualTo(nameof(Owner.Value));
    }

    /// <summary>Descriptor operations and notifications use dependency storage without invoking CLR accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValuesResetAndEventsBypassClrWrappers()
    {
        TypeDescriptor.Refresh(typeof(Owner));
        var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
        var owner = new Owner();
        var changes = 0;
        object? sender = null;
        EventHandler listener = (value, _) =>
        {
            sender = value;
            changes++;
        };
        descriptor.AddValueChanged(owner, listener);
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(Default);
        await Assert.That(descriptor.CanResetValue(owner)).IsFalse();
        descriptor.SetValue(owner, Input);
        owner.SetValue(Owner.ValueProperty, Next);
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(Next);
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsTrue();
        descriptor.ResetValue(owner);
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(Default);
        await Assert.That(descriptor.CanResetValue(owner)).IsFalse();
        await Assert.That(changes).IsEqualTo(AttachedDefault);
        await Assert.That(sender).IsSameReferenceAs(owner);
        descriptor.RemoveValueChanged(owner, listener);
        owner.SetValue(Owner.ValueProperty, Final);
        await Assert.That(changes).IsEqualTo(AttachedDefault);
        await Assert.That(owner.GetterCalls).IsEqualTo(0);
        await Assert.That(owner.SetterCalls).IsEqualTo(0);
    }

    /// <summary>Public attached accessors, hidden identities and unrelated targets retain native classifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedHiddenAndReadonlyClassification()
    {
        var attached = DependencyPropertyDescriptor.FromProperty(Attached.LevelProperty, typeof(Owner));
        await Assert.That(attached.Name).IsEqualTo("Attached.Level");
        await Assert.That(attached.IsAttached).IsTrue();
        await Assert.That(attached.IsReadOnly).IsFalse();
        await Assert.That(attached.Metadata.DefaultValue).IsEqualTo(AttachedDefault);
        var owner = new Owner();
        attached.SetValue(owner, Input);
        await Assert.That(Attached.GetLevel(owner)).IsEqualTo(Input);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(Owner.HiddenProperty, typeof(Owner))).IsNull();
        var foreign = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(DependencyObject));
        await Assert.That(foreign.IsAttached).IsTrue();
        await Assert.That(foreign.IsReadOnly).IsTrue();
        var readOnly = DependencyPropertyDescriptor.FromProperty(Owner.FlagProperty, typeof(Owner));
        await Assert.That(readOnly.IsReadOnly).IsTrue();
        await Assert.That((bool)readOnly.GetValue(owner)).IsFalse();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeDescriptor.GetProperties(typeof(Plain))[nameof(Plain.Value)])).IsNull();
        await Assert.That(DependencyPropertyDescriptor.FromName("Missing", typeof(Owner), typeof(Owner))).IsNull();
        await Assert.That(DependencyPropertyDescriptor.FromName(nameof(Owner.Value), typeof(Owner), typeof(Owner))).IsNotNull();
    }

    /// <summary>Designer coercion runs after metadata and keeps stage-specific coercion state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesignerCoercionComposesWithMetadata()
    {
        var descriptor = DependencyPropertyDescriptor.FromProperty(DesignerOwner.AmountProperty, typeof(DesignerOwner));
        var owner = new DesignerOwner();
        try
        {
            descriptor.DesignerCoerceValueCallback = static (_, value) => (int)value * DerivedDefault;
            await Assert.That(owner.GetValue(DesignerOwner.AmountProperty)).IsEqualTo(Default);
            owner.SetValue(DesignerOwner.AmountProperty, DesignedInput);
            await Assert.That(owner.GetValue(DesignerOwner.AmountProperty)).IsEqualTo(DesignerResult);
            descriptor.DesignerCoerceValueCallback = static (_, value) => (int)value - Default;
            owner.CoerceValue(DesignerOwner.AmountProperty);
            await Assert.That(owner.GetValue(DesignerOwner.AmountProperty)).IsEqualTo(DesignedInput);
            _ = owner.ReadValueSource(DesignerOwner.AmountProperty, out var flags);
            await Assert.That(flags.IsCoerced).IsTrue();
            descriptor.DesignerCoerceValueCallback = null!;
            owner.CoerceValue(DesignerOwner.AmountProperty);
            await Assert.That(owner.GetValue(DesignerOwner.AmountProperty)).IsEqualTo(MetadataResult);
        }
        finally
        {
            descriptor.DesignerCoerceValueCallback = null!;
        }
    }

    /// <summary>Lookup validates arguments in the native order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullLookupArgumentsRetainNativeNamesAndOrder()
    {
        await AssertNull(static () => DependencyPropertyDescriptor.FromProperty((DependencyProperty)null!, null!), "dependencyProperty");
        await AssertNull(static () => DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, null!), "targetType");
        await AssertNull(static () => DependencyPropertyDescriptor.FromProperty((PropertyDescriptor)null!), "property");
        await AssertNull(static () => DependencyPropertyDescriptor.FromName(null!, null!, null!), "name");
        await AssertNull(static () => DependencyPropertyDescriptor.FromName(nameof(Owner.Value), null!, null!), "ownerType");
        await AssertNull(static () => DependencyPropertyDescriptor.FromName(nameof(Owner.Value), typeof(Owner), null!), "targetType");
    }

    /// <summary>Checks the exact null-argument contract.</summary>
    /// <param name="action">The lookup.</param>
    /// <param name="parameter">The first invalid argument.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertNull(Action action, string parameter)
    {
        Exception? failure = null;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
    }
}
