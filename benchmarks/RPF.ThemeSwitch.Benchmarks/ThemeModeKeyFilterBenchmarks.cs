// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;
using RPF.Presentation;
using RPF.Themes;

namespace RPF.ThemeSwitch.Benchmarks;

/// <summary>
/// Switches the theme mode back and forth, which merges the dictionary that the application built before and names the changed keys, so that elements
/// that use none of them stay as they are. Without elements the switch measures the lookup of the cached dictionary and the notification alone.
/// A process allows one application, which belongs to the thread that created it, so run one parameter combination per process: select it with a filter such as
/// <c>*ThemeModeKeyFilterBenchmarks.Switch(Elements: 1000, References: True)*</c>.
/// </summary>
[MemoryDiagnoser]
public class ThemeModeKeyFilterBenchmarks
{
    /// <summary>The name of the theme mode property.</summary>
    private const string ThemeModeName = "ThemeMode";

    /// <summary>The name of the dark mode.</summary>
    private const string DarkName = "Dark";

    /// <summary>The name of the light mode.</summary>
    private const string LightName = "Light";

    /// <summary>The key of a brush that the Fluent theme defines, which an element can refer to.</summary>
    private const string ThemeKey = "ButtonBackground";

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

    /// <summary>The root of the tree, which keeps the elements alive.</summary>
    private StackPanel? _root;

    /// <summary>Whether the next switch goes to the dark mode.</summary>
    private bool _toDark = true;

    /// <summary>Gets or sets the number of elements of the tree, where 0 leaves only the lookup of the dictionary and the notification.</summary>
    [Params(0, 1000, 5000)]
    public int Elements { get; set; }

    /// <summary>Gets or sets whether each element refers to a key of the theme, so that the changed keys concern it, or reads no resource at all.</summary>
    [Params(false, true)]
    public bool References { get; set; }

    /// <summary>Creates the application and the tree, and builds both theme dictionaries once, so that every measured switch finds its dictionary cached.</summary>
    [GlobalSetup]
    public void Setup()
    {
        FluentTheme.Register();
        _application = new();
        ActivateApplication(_application);
        ModeProperty.SetValue(_application, Light);
        _root = new();
        for (var count = 0; count < Elements; count++)
        {
            var element = new Border();
            if (References)
            {
                element.SetResourceReference(Border.BackgroundProperty, ThemeKey);
            }

            _ = _root.Children.Add(element);
        }

        _root.Measure(new(MeasureExtent, MeasureExtent));
        ModeProperty.SetValue(_application, Dark);
        ModeProperty.SetValue(_application, Light);
    }

    /// <summary>Releases the application.</summary>
    [GlobalCleanup]
    public void Cleanup() => _application?.Shutdown();

    /// <summary>Switches between the light and the dark mode.</summary>
    [Benchmark]
    public void Switch()
    {
        ModeProperty.SetValue(_application, _toDark ? Dark : Light);
        _toDark = !_toDark;
    }

    /// <summary>Gets a predefined theme mode.</summary>
    /// <param name="name">The name of the mode.</param>
    /// <returns>The mode, boxed.</returns>
    private static object ModeValue(string name) =>
        ModeProperty.PropertyType.GetProperty(name, BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

    /// <summary>Publishes the application as the current one, as the host does after its construction.</summary>
    /// <param name="application">The application.</param>
    private static void ActivateApplication(Application application) => PresentationRuntime.ActivateApplication(application);
}
