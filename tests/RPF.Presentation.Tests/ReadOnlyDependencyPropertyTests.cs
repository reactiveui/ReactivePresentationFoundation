// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies authorization and reactive behavior of read-only properties.</summary>
public sealed class ReadOnlyDependencyPropertyTests
{
    /// <summary>The expected authorized value sequence.</summary>
    private static readonly object?[] AuthorizedValues = [0, 7, 0];

    /// <summary>Authorized updates publish values; public mutation paths preserve state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AuthorizedWritesAreReactiveAndUnauthorizedWritesAreRejected()
    {
        const int Updated = 7;
        var key = DependencyProperty.RegisterReadOnly("DerivedValue", typeof(int), typeof(FrameworkElement), new(0));
        var property = key.DependencyProperty;
        var owner = new FrameworkElement();
        var values = new List<object?>();
        using var observation = owner.ObserveValue(property).Subscribe(new Observer<object?>(values.Add));
        owner.SetValue(key, Updated);
        var updated = owner.GetValue(property);
        await Assert.That(() => owner.SetValue(property, 0)).Throws<InvalidOperationException>();
        await Assert.That(() => owner.SetCurrentValue(property, 0)).Throws<InvalidOperationException>();
        await Assert.That(() => owner.ClearValue(property)).Throws<InvalidOperationException>();
        await Assert.That(() => owner.SetTemplateValue(property, 0)).Throws<InvalidOperationException>();
        await Assert.That(property.ReadOnly).IsTrue();
        await Assert.That(updated).IsEqualTo(Updated);
        await Assert.That(owner.GetValue(property)).IsEqualTo(Updated);
        owner.ClearValue(key);
        await Assert.That(owner.GetValue(property)).IsEqualTo(0);
        await Assert.That(values).IsEquivalentTo(AuthorizedValues);
    }

    /// <summary>Keys authorize metadata and preserve validation and coercion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataRequiresMatchingKeyAndPreservesCoercion()
    {
        const int Maximum = 5;
        var key = DependencyProperty.RegisterAttachedReadOnly("Computed", typeof(int), typeof(DependencyObject), new(0), static value => value is int number && number >= 0);
        var other = DependencyProperty.RegisterReadOnly("Other", typeof(int), typeof(DependencyObject), new(0));
        var property = key.DependencyProperty;
        await Assert.That(() => property.OverrideMetadata(typeof(FrameworkElement), new(1))).Throws<InvalidOperationException>();
        await Assert.That(() => property.OverrideMetadata(typeof(FrameworkElement), new(1), other)).Throws<ArgumentException>();
        key.OverrideMetadata(typeof(FrameworkElement), new(1, null, static (_, value) => Math.Min((int)value!, Maximum)));
        var owner = new FrameworkElement();
        owner.SetValue(key, Maximum + 1);
        await Assert.That(owner.GetValue(property)).IsEqualTo(Maximum);
        await Assert.That(() => owner.SetValue(key, -1)).Throws<ArgumentException>();
        await Assert.That(owner.GetValue(property)).IsEqualTo(Maximum);
        owner.ClearValue(key);
        await Assert.That(owner.GetValue(property)).IsEqualTo(1);
    }
}
