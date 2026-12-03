// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Themes;

namespace RPF.ThemeSwitch.Benchmarks;

/// <summary>Switches the Fluent theme of an application whose measured tree holds buttons and plain elements.</summary>
[MemoryDiagnoser]
public class ThemeSwitchBenchmarks
{
    /// <summary>The name of the theme mode property.</summary>
    private const string ThemeModeName = "ThemeMode";

    /// <summary>The name of the dark mode.</summary>
    private const string DarkName = "Dark";

    /// <summary>The name of the light mode.</summary>
    private const string LightName = "Light";

    /// <summary>The number of plain elements for each button.</summary>
    private const int PlainPerButton = 4;

    /// <summary>The extent that the tree is measured with.</summary>
    private const double MeasureExtent = 100000D;

    /// <summary>The theme mode property of the application.</summary>
    private static readonly PropertyInfo ModeProperty = typeof(Application).GetProperty(ThemeModeName)!;

    /// <summary>The dark theme mode, boxed.</summary>
    private static readonly object Dark = ModeValue(DarkName);

    /// <summary>The light theme mode, boxed.</summary>
    private static readonly object Light = ModeValue(LightName);

    /// <summary>The application that the tree lives in.</summary>
    private Application? _application;

    /// <summary>Whether the next switch goes to the dark mode.</summary>
    private bool _toDark = true;

    /// <summary>Gets or sets the number of elements of the tree.</summary>
    [Params(10, 1000, 5000)]
    public int Elements { get; set; }

    /// <summary>Gets or sets whether every fifth element is a button with its template applied.</summary>
    [Params(false, true)]
    public bool Buttons { get; set; }

    /// <summary>Releases the application.</summary>
    [GlobalCleanup]
    public void Cleanup() => _application?.Shutdown();

    /// <summary>Switches between the light and the dark mode.</summary>
    [Benchmark]
    public void Switch()
    {
        if (_application is null)
        {
            Setup();
        }

        ModeProperty.SetValue(_application, _toDark ? Dark : Light);
        _toDark = !_toDark;
    }

    /// <summary>Gets a predefined theme mode.</summary>
    /// <param name="name">The name of the mode.</param>
    /// <returns>The mode, boxed.</returns>
    private static object ModeValue(string name) =>
        ModeProperty.PropertyType.GetProperty(name, BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

    /// <summary>Creates the application and the tree on the thread that runs the benchmark, and applies the light theme.</summary>
    private void Setup()
    {
        FluentTheme.Register();
        _application = new();
        ModeProperty.SetValue(_application, Light);
        var root = new StackPanel();
        var count = 0;
        while (count < Elements)
        {
            if (Buttons && count % (PlainPerButton + 1) == 0)
            {
                var button = new Button();
                _ = root.Children.Add(button);
                _ = button.ApplyTemplate();
                count += 1 + VisualTreeHelper.GetChildrenCount(button);
            }
            else
            {
                _ = root.Children.Add(new Border());
                count++;
            }
        }

        root.Measure(new(MeasureExtent, MeasureExtent));
        ModeProperty.SetValue(_application, Dark);
        ModeProperty.SetValue(_application, Light);
    }
}
