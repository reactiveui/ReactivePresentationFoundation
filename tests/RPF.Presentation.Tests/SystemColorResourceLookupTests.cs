// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Tests that resource lookup ends with the system colors, as in WPF: a system color key resolves to the color or to its brush.</summary>
public sealed class SystemColorResourceLookupTests
{
    /// <summary>Verifies an element outside any tree and application finds the brush and the color a system key stands for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemKeysResolveWithoutTreeOrApplication()
    {
        var element = new Border();
        var content = new FrameworkContentElement();

        await Assert.That(element.TryFindResource(SystemColors.ControlBrushKey)).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(element.FindResource(SystemColors.HighlightBrushKey)).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(element.FindResource(SystemColors.ControlColorKey)).IsEqualTo(SystemColors.ControlColor);
        await Assert.That(element.TryFindResource(SystemColors.InactiveSelectionHighlightBrushKey)).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(content.TryFindResource(SystemColors.WindowTextBrushKey)).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(element.TryFindResource("no such key")).IsNull();
    }

    /// <summary>Verifies a resource reference to a system key gives the property the system brush, and a resource in the tree with the same key wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceReferencesFollowSystemKeysUnlessTheTreeOverrides()
    {
        var plain = new Border();
        plain.SetResourceReference(Border.BackgroundProperty, SystemColors.HighlightBrushKey);
        var parent = new Border();
        parent.Resources[SystemColors.HighlightBrushKey] = Brushes.Red;
        var child = new Border();
        parent.Child = child;
        child.SetResourceReference(Border.BackgroundProperty, SystemColors.HighlightBrushKey);

        await Assert.That(plain.Background).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(child.TryFindResource(SystemColors.HighlightBrushKey)).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies every system color key resolves to a color or to a frozen brush of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryKeyResolves()
    {
        var element = new Border();
        var keys = 0;
        var resolved = 0;
        foreach (var property in typeof(SystemColors).GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            if (property.GetValue(null) is not ResourceKey key)
            {
                continue;
            }

            keys++;
            var expected = typeof(SystemColors).GetProperty(property.Name[..^"Key".Length])?.GetValue(null);
            var actual = element.TryFindResource(key);
            resolved += expected is not null && Equals(actual, expected) ? 1 : 0;
        }

        await Assert.That(keys).IsGreaterThan(0);
        await Assert.That(resolved).IsEqualTo(keys);
    }
}
