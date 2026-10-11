// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native item-serialization query declaration and accepted item states.</summary>
public sealed class ItemsControlSerializationTests
{
    /// <summary>The represented item used in local and external source modes.</summary>
    private const string Item = "item";

    /// <summary>Serialization follows native presence for both local and source-backed items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemSerializationQueryMatchesNative()
    {
        var method = typeof(ItemsControl).GetMethod(nameof(ItemsControl.ShouldSerializeItems))!;
        await Assert.That(method.IsPublic && !method.IsStatic && !method.IsVirtual).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()!.State).IsEqualTo(EditorBrowsableState.Never);

        var owner = new ItemsControl();
        await Assert.That(owner.ShouldSerializeItems()).IsFalse();
        _ = owner.Items.Add(Item);
        await Assert.That(owner.ShouldSerializeItems()).IsTrue();
        owner.Items.Clear();
        owner.ItemsSource = new[] { Item };
        await Assert.That(owner.ShouldSerializeItems()).IsTrue();
        owner.ItemsSource = null;
        await Assert.That(owner.ShouldSerializeItems()).IsFalse();
    }
}
