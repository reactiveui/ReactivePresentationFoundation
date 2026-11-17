// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies status bar item containers and horizontal entry layout.</summary>
public sealed class StatusBarTests
{
    /// <summary>The fixed width of each probe entry.</summary>
    private const double EntryWidth = 30;

    /// <summary>The fixed height of each probe entry.</summary>
    private const double EntryHeight = 10;

    /// <summary>The number of entries placed in the layout probe.</summary>
    private const int EntryCount = 2;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The padding the theme gives each side of a status bar item.</summary>
    private const double ItemPadding = 3;

    /// <summary>The padding of both sides of a status bar item.</summary>
    private const double ItemPaddings = 6;

    /// <summary>Status bars are items controls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsItemsControl()
    {
        var bar = new StatusBar();
        await Assert.That(bar is ItemsControl).IsTrue();
    }

    /// <summary>Plain items are wrapped in status bar item containers, while existing entries are reused.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrapsPlainItemsAndReusesStatusBarItems()
    {
        var bar = new ProbeStatusBar();
        var entry = new StatusBarItem();
        await Assert.That(bar.Container() is StatusBarItem).IsTrue();
        await Assert.That(bar.OwnsItem(entry)).IsTrue();
        await Assert.That(bar.OwnsItem("plain")).IsFalse();
    }

    /// <summary>Entries are placed side by side, so the desired size accumulates along the horizontal axis.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EntriesLayOutHorizontally()
    {
        var bar = new StatusBar();
        _ = bar.Items.Add(CreateEntry());
        _ = bar.Items.Add(CreateEntry());
        var host = new StackPanel();
        _ = host.Children.Add(bar);
        _ = bar.ApplyTemplate();
        bar.Measure(new(AvailableSize, AvailableSize));

        // The theme template of an item pads its content on every side.
        await Assert.That(bar.DesiredSize.Width).IsEqualTo((EntryWidth + ItemPaddings) * EntryCount);
        await Assert.That(bar.DesiredSize.Height).IsEqualTo(EntryHeight + ItemPaddings);
    }

    /// <summary>Creates an entry with a fixed-size probe element.</summary>
    /// <returns>The status bar item.</returns>
    private static StatusBarItem CreateEntry() => new()
    {
        Content = new Border { Width = EntryWidth, Height = EntryHeight },
    };

    /// <summary>Exposes the protected container hooks for focused assertions.</summary>
    private sealed class ProbeStatusBar : StatusBar
    {
        /// <summary>Creates a container through the status bar hook.</summary>
        /// <returns>The container.</returns>
        public DependencyObject Container() => GetContainerForItemOverride();

        /// <summary>Asks the status bar whether an item is its own container.</summary>
        /// <param name="item">The item.</param>
        /// <returns>True when the item is its own container.</returns>
        public bool OwnsItem(object item) => IsItemItsOwnContainerOverride(item);
    }
}
