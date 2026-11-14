// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies a read-only property that is inherited reaches the descendants of the element its owner set it on through its key.</summary>
public sealed class ReadOnlyInheritedPropertyTests
{
    /// <summary>The first value.</summary>
    private const string First = "first";

    /// <summary>The second value.</summary>
    private const string Second = "second";

    /// <summary>The key of a read-only attached property whose value is inherited.</summary>
    private static readonly DependencyPropertyKey OwnerNameKey = DependencyProperty.RegisterAttachedReadOnly(
        "OwnerName",
        typeof(string),
        typeof(ReadOnlyInheritedPropertyTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Verifies the children an element already has get the value, follow its changes and lose it when it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingDescendantsFollowTheValue()
    {
        var child = new Border();
        var parent = new StackPanel();
        _ = parent.Children.Add(child);

        parent.SetValue(OwnerNameKey, First);
        var first = child.GetValue(OwnerNameKey.DependencyProperty);
        parent.SetValue(OwnerNameKey, Second);
        var second = child.GetValue(OwnerNameKey.DependencyProperty);
        parent.ClearValue(OwnerNameKey);

        await Assert.That(first).IsEqualTo(First);
        await Assert.That(second).IsEqualTo(Second);
        await Assert.That(child.GetValue(OwnerNameKey.DependencyProperty)).IsNull();
    }

    /// <summary>Verifies an element that joins the tree later gets the value, and the property stays read-only for everyone without the key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterDescendantsGetTheValueAndCannotSetIt()
    {
        var parent = new StackPanel();
        parent.SetValue(OwnerNameKey, First);
        var child = new Border();
        _ = parent.Children.Add(child);

        await Assert.That(child.GetValue(OwnerNameKey.DependencyProperty)).IsEqualTo(First);
        await Assert.That(() => child.SetValue(OwnerNameKey.DependencyProperty, Second)).Throws<InvalidOperationException>();
        await Assert.That(child.GetValue(OwnerNameKey.DependencyProperty)).IsEqualTo(First);
    }
}
