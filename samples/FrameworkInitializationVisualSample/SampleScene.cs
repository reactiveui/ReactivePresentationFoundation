// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrameworkInitializationVisualSample;

/// <summary>Builds normal C# ownership and real compiled markup/template instances.</summary>
internal sealed class SampleScene
{
    /// <summary>The actual client width.</summary>
    private const double ClientWidth = 720;

    /// <summary>The actual client height.</summary>
    private const double ClientHeight = 360;

    /// <summary>The shared content inset.</summary>
    private const double ContentInset = 18;

    /// <summary>Stores actual normal-C# initialization order.</summary>
    private readonly List<string> _order = [];

    /// <summary>Stores the displayed initialization transcript.</summary>
    private readonly TextBlock _transcript = new();

    /// <summary>Initializes a new instance of the <see cref="SampleScene"/> class.</summary>
    internal SampleScene()
    {
        Window = new() { Title = "RPF real framework initialization sample", Width = ClientWidth, Height = ClientHeight, Background = Brushes.White };
        var panel = new StackPanel();
        var border = new Border { Background = Brushes.White, BorderBrush = Brushes.Black, BorderThickness = new(1), Padding = new(ContentInset) };
        var content = new ContentControl();
        var leaf = new TextBlock { Text = "Normal C#: leaf > content > border > panel > window", Foreground = Brushes.Black };
        Observe(leaf, "leaf");
        Observe(content, "content");
        Observe(border, "border");
        Observe(panel, "panel");
        Observe(Window, "window");
        content.Content = leaf;
        border.Child = content;
        _ = panel.Children.Add(border);
        Compiled = new();
        Compiled.InitializeComponent();
        var template = (DataTemplate)Compiled.Resources["ReadyRow"]!;
        FirstTemplate = (TextBlock)template.LoadContent();
        SecondTemplate = (TextBlock)template.LoadContent();
        _ = panel.Children.Add(Compiled);
        _ = panel.Children.Add(FirstTemplate);
        _ = panel.Children.Add(SecondTemplate);
        _ = panel.Children.Add(_transcript);
        Window.Content = panel;
        Window.Loaded += (_, _) => LoadedSawInitialized = Window.IsInitialized && panel.IsInitialized && border.IsInitialized && content.IsInitialized && leaf.IsInitialized;
        Window.Closed += (_, _) => ClosedCallbacks++;
    }

    /// <summary>Gets the real desktop window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the actual generated markup component.</summary>
    internal CompiledView Compiled { get; }

    /// <summary>Gets the first genuine compiled template instance.</summary>
    internal TextBlock FirstTemplate { get; }

    /// <summary>Gets the second genuine compiled template instance.</summary>
    internal TextBlock SecondTemplate { get; }

    /// <summary>Gets the actual normal-C# callback order.</summary>
    internal IReadOnlyList<string> Order => _order;

    /// <summary>Gets whether real Loaded delivery saw completed normal construction.</summary>
    internal bool LoadedSawInitialized { get; private set; }

    /// <summary>Gets the real Window.Closed callback count.</summary>
    internal int ClosedCallbacks { get; private set; }

    /// <summary>Registers ordinary callbacks before the corresponding actual attachment.</summary>
    /// <param name="element">The actual retained element.</param>
    /// <param name="name">The independently expected transcript label.</param>
    private void Observe(FrameworkElement element, string name)
    {
        element.Initialized += (_, _) =>
        {
            Program.Require(element.IsInitialized, "Initialized callback ran before its actual state committed.");
            _order.Add(name);
            _transcript.Text = "Observed Initialized: " + string.Join(" > ", _order);
        };
    }
}
