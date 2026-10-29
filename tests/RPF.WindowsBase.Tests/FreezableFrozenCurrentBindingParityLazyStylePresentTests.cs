// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks RPF's virtual style-provider extension during raw factory history capture; native Windows WPF execution remains unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityLazyStylePresentTests
{
    /// <summary>The style provider is called once for the prior read and again while capturing assignment history.</summary>
    private const int ExpectedPriorReadProviderCalls = 2;

    /// <summary>A successful one-shot style lookup supplies assignment history without a second provider call or a factory clone.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreshOneShotStyleValueSuppliesOldValueWithoutCloningPrototype()
    {
        var prototype = new Probe();
        prototype.Freeze();
        var styleChild = new Probe();
        var replacement = new Probe();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var metadata = System.Windows.PropertyMetadata.CreateFreezableDefault(prototype, (_, args) => changes.Add(args));
        var property = DependencyProperty.RegisterAttached($"LazyStylePresent{Guid.NewGuid():N}", typeof(Probe), typeof(FreezableFrozenCurrentBindingParityLazyStylePresentTests), metadata);
        var owner = new Owner(property, styleChild);

        // TryGetDefaultStyleValue is an RPF virtual extension, not a native WPF
        // callback contract. A fresh assignment captures its first successful
        // lookup as history without materializing the factory default.
        owner.SetValue(property, replacement);

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsSameReferenceAs(styleChild);
        await Assert.That(changes[0].OldValue).IsSameReferenceAs(styleChild);
        await Assert.That(changes[0].NewValue).IsSameReferenceAs(replacement);
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(owner.TryReadAcceptedValueSource(property, out var source, out var flags)).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.ProviderCalls).IsEqualTo(1);
        await Assert.That(prototype.Creates).IsEqualTo(0);
    }

    /// <summary>An ordinary style read consumes the one-shot provider without persisting an accepted source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PriorStyleReadLeavesAssignmentHistoryToLazyFactoryDefault()
    {
        var prototype = new Probe();
        prototype.Freeze();
        var styleChild = new Probe();
        var replacement = new Probe();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var metadata = System.Windows.PropertyMetadata.CreateFreezableDefault(prototype, (_, args) => changes.Add(args));
        var property = DependencyProperty.RegisterAttached($"LazyStylePresentPrimed{Guid.NewGuid():N}", typeof(Probe), typeof(FreezableFrozenCurrentBindingParityLazyStylePresentTests), metadata);
        var owner = new Owner(property, styleChild);

        // This RPF virtual extension returns an ordinary read result without
        // persisting an accepted theme-style entry. Native WPF remains unverified.
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(styleChild);
        await Assert.That(owner.TryReadAcceptedValueSource(property, out var styleSource, out var styleFlags)).IsFalse();
        await Assert.That(styleSource).IsEqualTo(BaseValueSourceInternal.Unknown);
        await Assert.That(styleFlags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(owner.ProviderCalls).IsEqualTo(1);
        await Assert.That(prototype.Creates).IsEqualTo(0);

        owner.SetValue(property, replacement);

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(owner.ProviderCalls).IsEqualTo(ExpectedPriorReadProviderCalls);
        await Assert.That(prototype.Creates).IsEqualTo(0);
        await Assert.That(changes[0].NewValue).IsSameReferenceAs(replacement);

        var old = (Probe)changes[0].OldValue;
        await Assert.That(ReferenceEquals(old, styleChild)).IsFalse();
        await Assert.That(ReferenceEquals(old, prototype)).IsFalse();
        await Assert.That(ReferenceEquals(old, replacement)).IsFalse();
        await Assert.That(old.IsFrozen).IsFalse();
        await Assert.That(changes[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(prototype.Creates).IsEqualTo(1);
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(replacement);
        await Assert.That(owner.TryReadAcceptedValueSource(property, out var source, out var flags)).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.ProviderCalls).IsEqualTo(ExpectedPriorReadProviderCalls);
        await Assert.That(prototype.Creates).IsEqualTo(1);
    }

    /// <summary>Supplies a style child only for the first matching lookup.</summary>
    /// <param name="property">The isolated factory-backed property.</param>
    /// <param name="styleChild">The exact old effective value.</param>
    private sealed class Owner(DependencyProperty property, Probe styleChild) : DependencyObject
    {
        /// <summary>Gets the number of matching provider calls.</summary>
        internal int ProviderCalls { get; private set; }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            value = null;
            if (!ReferenceEquals(dependencyProperty, property))
            {
                return false;
            }

            ProviderCalls++;
            if (ProviderCalls != 1)
            {
                return false;
            }

            value = styleChild;
            return true;
        }
    }

    /// <summary>Counts factory clones independently of the style and replacement children.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets the number of clones requested from this exact instance.</summary>
        internal int Creates { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            Creates++;
            return new Probe();
        }
    }
}
