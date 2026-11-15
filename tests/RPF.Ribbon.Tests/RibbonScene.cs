// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls.Ribbon;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>A ribbon with its own default style in a shown window, as an application has it.</summary>
internal sealed class RibbonScene : IDisposable
{
    /// <summary>The width of the window.</summary>
    internal const double Width = 800;

    /// <summary>The height of the window.</summary>
    internal const double Height = 300;

    /// <summary>The number of times the window is laid out and the queued work is run, which lets what one pass queues take effect.</summary>
    private const int LayoutPasses = 4;

    /// <summary>Initializes a new instance of the <see cref="RibbonScene"/> class, shows the window and lays it out.</summary>
    /// <param name="window">The window that shows the ribbon.</param>
    /// <param name="ribbon">The ribbon.</param>
    private RibbonScene(Window window, WpfRibbon ribbon)
    {
        Window = window;
        Ribbon = ribbon;
    }

    /// <summary>Gets the ribbon.</summary>
    internal WpfRibbon Ribbon { get; }

    /// <summary>Gets the window.</summary>
    internal Window Window { get; }

    /// <summary>Closes the window.</summary>
    public void Dispose() => Window.Close();

    /// <summary>Creates a scene whose ribbon has tabs, in a window of the default size.</summary>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonScene Create(params RibbonTab[] tabs) => Create(Width, Height, tabs);

    /// <summary>Creates a scene whose ribbon has tabs, in a window of a size.</summary>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonScene Create(double width, double height, params RibbonTab[] tabs)
    {
        WpfRibbon ribbon = new();
        foreach (var tab in tabs)
        {
            _ = ribbon.Items.Add(tab);
        }

        Window window = new() { Content = ribbon, Width = width, Height = height };
        window.Show();
        RibbonScene scene = new(window, ribbon);
        scene.Layout();
        return scene;
    }

    /// <summary>Creates a scene of a ribbon that is made by the caller, in a window of the default size.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonScene Show(WpfRibbon ribbon)
    {
        Window window = new() { Content = ribbon, Width = Width, Height = Height };
        window.Show();
        RibbonScene scene = new(window, ribbon);
        scene.Layout();
        return scene;
    }

    /// <summary>Lays out the window and runs the queued work until nothing changes any more.</summary>
    internal void Layout()
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            KeyTipScene.Pump();
            Window.UpdateLayout();
        }
    }
}
