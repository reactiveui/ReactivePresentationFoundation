// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Xaml;
using BenchmarkDotNet.Attributes;

namespace RPF.ThemeSwitch.Benchmarks;

/// <summary>Measures saving objects as XAML.</summary>
public class XamlSaveBenchmarks
{
    /// <summary>A panel with children that have public types only.</summary>
    private readonly StackPanel _panel = CreatePanel();

    /// <summary>A reference to a system color, whose key has an internal type.</summary>
    private readonly DynamicResourceExtension _systemColor = new(SystemColors.HighlightBrushKey);

    /// <summary>Saves the panel.</summary>
    /// <returns>The XAML.</returns>
    [Benchmark]
    public string SavePanel() => XamlServices.Save(_panel);

    /// <summary>Saves the reference to the system color.</summary>
    /// <returns>The XAML.</returns>
    [Benchmark]
    public string SaveSystemColorReference() => XamlServices.Save(_systemColor);

    /// <summary>Creates the panel.</summary>
    /// <returns>The panel with its children.</returns>
    private static StackPanel CreatePanel()
    {
        const int Children = 20;
        var panel = new StackPanel();
        for (var index = 0; index < Children; index++)
        {
            _ = panel.Children.Add(new Border { Margin = new(index), Child = new TextBlock { Text = "Text" } });
        }

        return panel;
    }
}
