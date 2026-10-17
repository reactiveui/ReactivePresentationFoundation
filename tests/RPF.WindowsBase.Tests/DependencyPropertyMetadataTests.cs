// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies owner metadata preserves one inherited callback for each effective property change.</summary>
public sealed class DependencyPropertyMetadataTests
{
    /// <summary>The second distinct effective property value.</summary>
    private const int SecondValue = 2;

    /// <summary>The notification recorded by the original owner's metadata callback.</summary>
    private const string OriginalCallbackName = "original";

    /// <summary>Multiple additional owners share default callbacks without multiplying any owner's notifications.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task DefaultMetadataAdditionalOwnersKeepCallbacksSingle()
    {
        var callbacks = 0;
        var property = DependencyProperty.Register(nameof(DefaultMetadataAdditionalOwnersKeepCallbacksSingle), typeof(int), typeof(OriginalOwner), new(0, (_, _) => callbacks++));
        var original = new OriginalOwner();
        original.SetValue(property, 1);
        var beforeRegistration = callbacks;
        _ = property.AddOwner(typeof(AdditionalOwner));
        _ = property.AddOwner(typeof(SecondAdditionalOwner));
        var previous = callbacks;
        new AdditionalOwner().SetValue(property, 1);
        var firstAdditional = callbacks - previous;
        previous = callbacks;
        new SecondAdditionalOwner().SetValue(property, 1);
        var secondAdditional = callbacks - previous;
        previous = callbacks;
        original.SetValue(property, SecondValue);
        var originalAfterRegistration = callbacks - previous;
        await Assert.That(beforeRegistration).IsEqualTo(1);
        await Assert.That(firstAdditional).IsEqualTo(1);
        await Assert.That(secondAdditional).IsEqualTo(1);
        await Assert.That(originalAfterRegistration).IsEqualTo(1);
    }

    /// <summary>An unrelated additional owner's explicit metadata does not inherit the original owner's callback.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ExplicitUnrelatedOwnerMetadataUsesOnlyItsCallback()
    {
        var callbacks = new List<string>();
        var property = DependencyProperty.Register(
            nameof(ExplicitUnrelatedOwnerMetadataUsesOnlyItsCallback),
            typeof(int),
            typeof(OriginalOwner),
            new(0, (_, _) => callbacks.Add(OriginalCallbackName)));
        _ = property.AddOwner(typeof(AdditionalOwner), new(0, (_, _) => callbacks.Add("additional")));
        new AdditionalOwner().SetValue(property, 1);
        var additionalCallbacks = callbacks.ToArray();
        callbacks.Clear();
        new OriginalOwner().SetValue(property, 1);
        var originalCallbacks = callbacks.ToArray();
        await Assert.That(additionalCallbacks).IsEquivalentTo(["additional"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(originalCallbacks).IsEquivalentTo([OriginalCallbackName], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A derived additional owner still inherits metadata through its CLR base-owner chain.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ExplicitDerivedOwnerMetadataMergesBaseCallback()
    {
        var callbacks = new List<string>();
        var property = DependencyProperty.Register(
            nameof(ExplicitDerivedOwnerMetadataMergesBaseCallback),
            typeof(int),
            typeof(OriginalOwner),
            new(0, (_, _) => callbacks.Add(OriginalCallbackName)));
        _ = property.AddOwner(typeof(DerivedOwner), new(0, (_, _) => callbacks.Add("derived")));
        new DerivedOwner().SetValue(property, 1);
        await Assert.That(callbacks).IsEquivalentTo([OriginalCallbackName, "derived"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>An unrelated owner's unspecified default retains the original registration default.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ExplicitUnrelatedOwnerMetadataRetainsUnspecifiedDefault()
    {
        var property = DependencyProperty.Register(nameof(ExplicitUnrelatedOwnerMetadataRetainsUnspecifiedDefault), typeof(int), typeof(OriginalOwner), new(SecondValue));
        var metadata = new System.Windows.PropertyMetadata();
        _ = property.AddOwner(typeof(AdditionalOwner), metadata);
        await Assert.That(metadata.DefaultValue).IsEqualTo(SecondValue);
    }

    /// <summary>Derived owner overrides inherit one callback after default metadata has been shared with other owners.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task OverrideAfterSharedDefaultMetadataInheritsCallbacksOnce()
    {
        var inherited = 0;
        var overridden = 0;
        var property = DependencyProperty.Register(nameof(OverrideAfterSharedDefaultMetadataInheritsCallbacksOnce), typeof(int), typeof(OriginalOwner), new(0, (_, _) => inherited++));
        _ = property.AddOwner(typeof(AdditionalOwner));
        _ = property.AddOwner(typeof(SecondAdditionalOwner));
        property.OverrideMetadata(typeof(DerivedOwner), new(0, (_, _) => overridden++));
        new DerivedOwner().SetValue(property, 1);
        var derivedInherited = inherited;
        var derivedOverride = overridden;
        inherited = 0;
        overridden = 0;
        new OriginalOwner().SetValue(property, 1);
        var originalInherited = inherited;
        var originalOverride = overridden;
        await Assert.That(derivedInherited).IsEqualTo(1);
        await Assert.That(derivedOverride).IsEqualTo(1);
        await Assert.That(originalInherited).IsEqualTo(1);
        await Assert.That(originalOverride).IsEqualTo(0);
    }

    /// <summary>Represents the dependency property's original registration owner.</summary>
    private class OriginalOwner : DependencyObject;

    /// <summary>Represents a separately registered owner sharing the default metadata.</summary>
    private sealed class AdditionalOwner : DependencyObject;

    /// <summary>Represents another separately registered owner sharing the default metadata.</summary>
    private sealed class SecondAdditionalOwner : DependencyObject;

    /// <summary>Represents an original-owner subclass supplying explicit metadata.</summary>
    private sealed class DerivedOwner : OriginalOwner;
}
