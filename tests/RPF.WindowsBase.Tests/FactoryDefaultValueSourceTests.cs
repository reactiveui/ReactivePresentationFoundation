// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native factory-default provenance through mutation and immutable publication.</summary>
public sealed class FactoryDefaultValueSourceTests
{
    /// <summary>The uncertified extension value.</summary>
    private const int CustomValue = 7;

    /// <summary>All clone variants retain nonlocal defaults and actual promoted assignments.</summary>
    /// <param name="read">Whether the factory default was materialized before cloning.</param>
    /// <param name="mutate">Whether the materialized collection was promoted by mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FactorySourcesSurviveCloningAndFreezing(bool read, bool mutate)
    {
        var owner = new TransformGroup();
        if (read || mutate)
        {
            _ = owner.Children;
        }

        if (mutate)
        {
            owner.Children.Add(new TranslateTransform());
        }

        foreach (var copy in new[] { owner.Clone(), owner.CloneCurrentValue(), (TransformGroup)owner.GetAsFrozen(), (TransformGroup)owner.GetCurrentValueAsFrozen() })
        {
            await AssertSource(copy, mutate);
        }

        await AssertSource(owner, mutate);
        owner.Freeze();
        await AssertSource(owner, mutate);
        var foreignSource = await Task.Run(() => owner.ReadValueSource(TransformGroup.ChildrenProperty, out _));
        await Assert.That(foreignSource).IsEqualTo(mutate ? BaseValueSourceInternal.Local : BaseValueSourceInternal.Default);
    }

    /// <summary>Clear creates a fresh nonlocal default and editing the retired collection cannot repromote it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingPromotionRetiresTheOldCollection()
    {
        var owner = new TransformGroup();
        var original = owner.Children;
        await AssertSource(owner, false);
        original.Add(new TranslateTransform());
        await AssertSource(owner, true);
        await Assert.That(owner.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(original);
        owner.ClearValue(TransformGroup.ChildrenProperty);
        await AssertSource(owner, false);
        var replacement = owner.Children;
        original.Add(new ScaleTransform());
        await Assert.That(owner.Children).IsSameReferenceAs(replacement);
        await AssertSource(owner, false);
    }

    /// <summary>Explicit assignment of a cached default changes source even though the object is identical.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameReferenceAssignmentIsLocal()
    {
        var owner = new TransformGroup();
        owner.SetValue(TransformGroup.ChildrenProperty, owner.Children);
        await Assert.That(owner.ReadValueSource(TransformGroup.ChildrenProperty, out var flags)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(owner.Children);
    }

    /// <summary>Freeze certifies actual defaults but preserves unknown extension outputs without later getter calls.</summary>
    /// <param name="custom">Whether the extension supplies an uncertified fallback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenObservedDefaultsRemainDistinctFromExtensionFallbacks(bool custom)
    {
        var owner = new ScalarOwner { Custom = custom };
        _ = owner.GetValue(ScalarOwner.ValueProperty);
        owner.Freeze();
        var calls = owner.GetterCalls;
        var source = await Task.Run(() => owner.ReadValueSource(ScalarOwner.ValueProperty, out _));
        await Assert.That(source).IsEqualTo(custom ? BaseValueSourceInternal.Unknown : BaseValueSourceInternal.Default);
        await Assert.That(owner.GetterCalls).IsEqualTo(calls);
        await Assert.That(owner.GetValue(ScalarOwner.ValueProperty)).IsEqualTo(custom ? CustomValue : 0);
    }

    /// <summary>Ordinary owners promote through the same actual local pipeline without inspection creating a default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryFactoryInspectionIsLazyAndMutationPromotes()
    {
        var owner = new OrdinaryOwner();
        await Assert.That(owner.ReadValueSource(OrdinaryOwner.ChildrenProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(owner.FactoryCalls).IsEqualTo(0);
        var collection = (TransformCollection)owner.GetValue(OrdinaryOwner.ChildrenProperty);
        var calls = owner.FactoryCalls;
        await Assert.That(owner.ReadValueSource(OrdinaryOwner.ChildrenProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(owner.FactoryCalls).IsEqualTo(calls);
        collection.Add(new TranslateTransform());
        calls = owner.FactoryCalls;
        await Assert.That(owner.ReadValueSource(OrdinaryOwner.ChildrenProperty, out var flags)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.FactoryCalls).IsEqualTo(calls);
        await Assert.That(owner.ReadLocalValue(OrdinaryOwner.ChildrenProperty)).IsSameReferenceAs(collection);
    }

    /// <summary>Checks the native source, modifier, local-slot and collection-content observations.</summary>
    /// <param name="owner">The actual factory owner.</param>
    /// <param name="promoted">Whether a mutation created a local assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSource(TransformGroup owner, bool promoted)
    {
        await Assert.That(owner.ReadValueSource(TransformGroup.ChildrenProperty, out var flags)).IsEqualTo(promoted ? BaseValueSourceInternal.Local : BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(ReferenceEquals(owner.ReadLocalValue(TransformGroup.ChildrenProperty), DependencyProperty.UnsetValue)).IsEqualTo(!promoted);
        await Assert.That(owner.Children.Count).IsEqualTo(promoted ? 1 : 0);
    }

    /// <summary>Exposes the ordinary owner path with an observable factory.</summary>
    private sealed class OrdinaryOwner : DependencyObject
    {
        /// <summary>The actual registered factory identity.</summary>
        internal static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
            "Children",
            typeof(TransformCollection),
            typeof(OrdinaryOwner),
            System.Windows.PropertyMetadata.CreateFreezableDefault(CreatePrototype()));

        /// <summary>Gets the factory evaluation count.</summary>
        internal int FactoryCalls { get; private set; }

        /// <inheritdoc/>
        internal override Freezable GetFactoryDefault(DependencyProperty property, Freezable prototype)
        {
            FactoryCalls++;
            return base.GetFactoryDefault(property, prototype);
        }

        /// <summary>Creates the immutable metadata prototype.</summary>
        /// <returns>The frozen collection.</returns>
        private static TransformCollection CreatePrototype()
        {
            var value = new TransformCollection();
            value.Freeze();
            return value;
        }
    }

    /// <summary>Exposes a scalar default and an intentionally uncertified fallback producer.</summary>
    private sealed class ScalarOwner : Freezable
    {
        /// <summary>The independently registered scalar identity.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(ScalarOwner), new(0));

        /// <summary>Gets or sets whether the extension replaces normal fallback resolution.</summary>
        internal bool Custom { get; set; }

        /// <summary>Gets the observable getter count.</summary>
        internal int GetterCalls { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ScalarOwner();

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            GetterCalls++;
            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty) =>
            Custom && ReferenceEquals(dependencyProperty, ValueProperty) ? CustomValue : base.ResolveFallbackValue(dependencyProperty);
    }
}
