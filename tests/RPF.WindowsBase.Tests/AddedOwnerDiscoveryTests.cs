// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native lazy classification history across AddOwner and actual component metadata refresh.</summary>
[NotInParallel]
public sealed class AddedOwnerDiscoveryTests
{
    /// <summary>Warm attached classification survives AddOwner while fresh added-owner types use local-only discovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddedOwnerClassificationRetainsNativeHistory()
    {
        _ = OriginalOwner.AttachedValueProperty;
        var warm = new AddedTarget();
        await Assert.That(Present(warm, PropertyFilterOptions.Valid)).IsTrue();
        _ = OriginalOwner.AttachedValueProperty.AddOwner(typeof(AddedTarget));
        await Assert.That(Present(warm, PropertyFilterOptions.Valid)).IsTrue();
        var fresh = new AddedDerived();
        await Assert.That(Present(fresh, PropertyFilterOptions.Valid)).IsFalse();
        fresh.SetValue(OriginalOwner.AttachedValueProperty, 0);
        await Assert.That(Present(fresh, PropertyFilterOptions.SetValues)).IsTrue();
        await Assert.That(Present(fresh, PropertyFilterOptions.Valid)).IsFalse();
        await Assert.That(Present(fresh, PropertyFilterOptions.UnsetValues)).IsFalse();
        await Assert.That(Present(fresh, PropertyFilterOptions.All)).IsTrue();
        fresh.ClearValue(OriginalOwner.AttachedValueProperty);
        await Assert.That(Present(fresh, PropertyFilterOptions.All)).IsFalse();
        await Assert.That(Present(new OwnerDerived(), PropertyFilterOptions.Valid)).IsTrue();
        _ = TypeDescriptor.GetProperties(typeof(AddedTarget));
        TypeDescriptor.Refresh(typeof(AddedTarget));
        await Assert.That(Present(warm, PropertyFilterOptions.Valid)).IsFalse();
    }

    /// <summary>Set-only inspection observes direct/internal state without prematurely freezing attached classification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetOnlyQueryKeepsAttachedDecisionLazy()
    {
        var target = new LazyTarget();
        target.SetValue(OriginalOwner.AttachedValueProperty, 0);
        await Assert.That(Present(target, PropertyFilterOptions.SetValues)).IsTrue();
        _ = OriginalOwner.AttachedValueProperty.AddOwner(typeof(LazyTarget));
        await Assert.That(Present(target, PropertyFilterOptions.Valid)).IsFalse();
        await Assert.That(Present(target, PropertyFilterOptions.SetValues)).IsTrue();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(OriginalOwner.AttachedValueProperty, typeof(LazyTarget))!.IsAttached).IsTrue();
    }

    /// <summary>Reads fixture visibility through the real extended descriptor.</summary>
    /// <param name="target">The component.</param>
    /// <param name="filter">The selected categories.</param>
    /// <returns>Whether this fixture registration is visible.</returns>
    private static bool Present(DependencyObject target, PropertyFilterOptions filter) =>
        TypeDescriptor.GetProvider(target).GetExtendedTypeDescriptor(target)!.GetProperties([new PropertyFilterAttribute(filter)])["OriginalOwner.AttachedValue"] is not null;

    /// <summary>The original owner exposes valid attached accessors without a CLR property.</summary>
    public class OriginalOwner : DependencyObject
    {
        /// <summary>The shared identity.</summary>
        public static readonly DependencyProperty AttachedValueProperty = DependencyProperty.RegisterAttached("AttachedValue", typeof(int), typeof(OriginalOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The component.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
        public static int GetAttachedValue(DependencyObject target) => (int)target.GetValue(AttachedValueProperty);
    }

    /// <summary>An added owner without a CLR wrapper.</summary>
    public class AddedTarget : DependencyObject
    {
        /// <summary>Gets an ordinary unrelated property.</summary>
        public int Other => 0;
    }

    /// <summary>A previously unobserved descendant of the added owner.</summary>
    public sealed class AddedDerived : AddedTarget;

    /// <summary>A descendant of the original owner remains attachable.</summary>
    public sealed class OwnerDerived : OriginalOwner;

    /// <summary>A separate target for observing only direct/internal state before AddOwner.</summary>
    public sealed class LazyTarget : DependencyObject
    {
        /// <summary>Gets an ordinary unrelated property.</summary>
        public int Other => 0;
    }
}
