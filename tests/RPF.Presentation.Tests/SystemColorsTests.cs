// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the system color catalogue: its member count, the frozen brushes, and the identity of its resource keys.</summary>
public sealed class SystemColorsTests
{
    /// <summary>The number of public static members that the system color catalogue exposes.</summary>
    private const int ExpectedMemberCount = 152;

    /// <summary>The number of public static members is the WPF count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CatalogueExposesTheWpfMemberCount()
    {
        var count = typeof(SystemColors).GetProperties(BindingFlags.Public | BindingFlags.Static).Length;
        await Assert.That(count).IsEqualTo(ExpectedMemberCount);
    }

    /// <summary>The window color is white and its brush is frozen and carries the same color.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowBrushIsFrozenAndCarriesTheWindowColor()
    {
        await Assert.That(SystemColors.WindowColor).IsEqualTo(Colors.White);
        await Assert.That(SystemColors.WindowBrush.IsFrozen).IsTrue();
        await Assert.That(SystemColors.WindowBrush.Color).IsEqualTo(SystemColors.WindowColor);
    }

    /// <summary>A resource key reports the name of the property it identifies, and the same key is returned on each read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceKeysCarryTheirPropertyName()
    {
        await Assert.That(SystemColors.WindowBrushKey.ToString()).IsEqualTo(nameof(SystemColors.WindowBrushKey));
        await Assert.That(SystemColors.WindowBrushKey).IsSameReferenceAs(SystemColors.WindowBrushKey);
    }
}
