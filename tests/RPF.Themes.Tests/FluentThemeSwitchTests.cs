// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace RPF.Themes.Tests;

/// <summary>Tests that controls that already exist show the values of a theme after the theme dictionary of the application or of a window was replaced.</summary>
[NotInParallel]
public sealed class FluentThemeSwitchTests
{
    /// <summary>The name of the none theme mode.</summary>
    private const string None = "None";

    /// <summary>The name of the light theme mode.</summary>
    private const string Light = "Light";

    /// <summary>The name of the dark theme mode.</summary>
    private const string Dark = "Dark";

    /// <summary>The name of the system theme mode.</summary>
    private const string SystemMode = "System";

    /// <summary>The bounded time that the owner thread of a test has.</summary>
    private const int TimeoutSeconds = 120;

    /// <summary>The number of list items.</summary>
    private const int ItemCount = 2;

    /// <summary>The key of a value that a static reference reads.</summary>
    private const string StaticKey = "SwitchStaticKey";

    /// <summary>The key of a value that a dynamic reference reads.</summary>
    private const string DynamicKey = "SwitchDynamicKey";

    /// <summary>Initializes the packaging URI parser before the tests construct pack URIs.</summary>
    static FluentThemeSwitchTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Every brush of a tree that exists before an application switches its mode equals the brush of a tree created after the switch.</summary>
    /// <param name="first">The first mode.</param>
    /// <param name="second">The second mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Light, Dark)]
    [Arguments(Dark, Light)]
    [Arguments(Light, None)]
    [Arguments(None, Dark)]
    public async Task ApplicationSwitchEqualsAFreshTree(string first, string second)
    {
        var result = await OnOwner(() =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(first));
            AddProbeStyle(application.Resources);
            var live = BuildTree();
            Expand(live);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(second));
            Expand(live);
            var switched = Snapshot(live);
            var fresh = BuildTree();
            Expand(fresh);
            var expected = Snapshot(fresh);
            application.Shutdown();
            return (switched, expected);
        });
        await Assert.That(result.switched).IsEqualTo(result.expected);
    }

    /// <summary>Every brush of a tree in a window that exists before the window switches its mode equals the brush of a tree created after the switch.</summary>
    /// <param name="first">The first mode.</param>
    /// <param name="second">The second mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Light, Dark)]
    [Arguments(Dark, Light)]
    [Arguments(Dark, None)]
    public async Task WindowSwitchEqualsAFreshTree(string first, string second)
    {
        var result = await OnOwner(() =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            AddProbeStyle(application.Resources);
            var window = new Window { Content = BuildTree() };
            FluentThemeAccess.Register(application, window);
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(first));
            var live = (DependencyObject)window.Content;
            Expand(live);
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(second));
            Expand(live);
            var switched = Snapshot(live);
            var other = new Window { Content = BuildTree() };
            FluentThemeAccess.Register(application, other);
            FluentThemeAccess.SetMode(other, FluentThemeAccess.Mode(second));
            var fresh = (DependencyObject)other.Content;
            Expand(fresh);
            var expected = Snapshot(fresh);
            application.Shutdown();
            return (switched, expected);
        });
        await Assert.That(result.switched).IsEqualTo(result.expected);
    }

    /// <summary>A tree that exists before the system theme changes equals a fresh tree after the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemThemeChangeEqualsAFreshTree()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetSystemTheme(true);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(SystemMode));
            AddProbeStyle(application.Resources);
            var live = BuildTree();
            Expand(live);
            FluentThemeAccess.SetSystemTheme(false);
            Expand(live);
            var switched = Snapshot(live);
            var fresh = BuildTree();
            Expand(fresh);
            var expected = Snapshot(fresh);
            FluentThemeAccess.SetSystemTheme(null);
            application.Shutdown();
            return (switched, expected);
        });
        await Assert.That(result.switched).IsEqualTo(result.expected);
    }

    /// <summary>The system theme follows the preference of the color source, even while its colors stay the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemThemeFollowsThePreferenceOfTheColorSource()
    {
        var result = await OnOwner(static () =>
        {
            var original = PresentationRuntime.SystemColorSource;
            var source = new PreferenceSource { PrefersLightColors = true };
            var application = new Application();
            FluentThemeAccess.Activate(application);
            try
            {
                FluentThemeAccess.SetSystemTheme(null);
                PresentationRuntime.SystemColorSource = source;
                FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(SystemMode));
                var tree = BuildTree();
                Expand(tree);
                var light = Snapshot(tree);
                source.PrefersLightColors = false;
                PresentationRuntime.NotifySystemSettingsChanged();
                Expand(tree);
                var dark = Snapshot(tree);
                FluentThemeAccess.SetSystemTheme(false);
                var fresh = BuildTree();
                Expand(fresh);
                return (light, dark, expected: Snapshot(fresh));
            }
            finally
            {
                FluentThemeAccess.SetSystemTheme(null);
                PresentationRuntime.SystemColorSource = original;
                application.Shutdown();
            }
        });
        await Assert.That(result.dark).IsEqualTo(result.expected);
        await Assert.That(result.dark).IsNotEqualTo(result.light);
    }

    /// <summary>A switch of the theme refreshes the elements that read theme resources and leaves the elements that read none as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SwitchSkipsElementsThatReadNoResources()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            var plain = new Border();
            var button = new Button { Content = "one" };
            var host = new StackPanel();
            _ = host.Children.Add(plain);
            _ = host.Children.Add(button);
            Expand(host);
            var plainBefore = FluentThemeAccess.RefreshCount(plain);
            var buttonBefore = FluentThemeAccess.RefreshCount(button);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            var state = (FluentThemeAccess.RefreshCount(plain) - plainBefore, FluentThemeAccess.RefreshCount(button) - buttonBefore);
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Item1).IsEqualTo(0);
        await Assert.That(result.Item2).IsGreaterThan(0);
    }

    /// <summary>A switch of the theme mode of a window walks the tree of that window only, as the tree walk of WPF starts at the window, and leaves the elements of another window alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowSwitchLeavesTheElementsOfAnotherWindowAlone()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            var inside = new Button { Content = "inside" };
            var outside = new Button { Content = "outside" };
            var window = new Window { Content = inside };
            var other = new Window { Content = outside };
            FluentThemeAccess.Register(application, window);
            FluentThemeAccess.Register(application, other);
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Light));
            FluentThemeAccess.SetMode(other, FluentThemeAccess.Mode(Light));
            Expand(inside);
            Expand(outside);
            var insideBefore = FluentThemeAccess.RefreshCount(inside);
            var outsideBefore = FluentThemeAccess.RefreshCount(outside);
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Dark));
            var state = (FluentThemeAccess.RefreshCount(inside) - insideBefore, FluentThemeAccess.RefreshCount(outside) - outsideBefore);
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Item1).IsGreaterThan(0);
        await Assert.That(result.Item2).IsEqualTo(0);
    }

    /// <summary>Switching back to a theme the application built before merges the same dictionary and builds none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SwitchBackReusesTheBuiltDictionary()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            var light = application.Resources.MergedDictionaries[0];
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            var buildsAfterDark = FluentThemeAccess.ThemeBuilds(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            var state = (buildsAfterDark, FluentThemeAccess.ThemeBuilds(application), ReferenceEquals(light, application.Resources.MergedDictionaries[0]));
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Item2).IsEqualTo(result.buildsAfterDark);
        await Assert.That(result.Item3).IsTrue();
    }

    /// <summary>A disabled control takes the trigger values of the new theme, and the value of a static reference stays the old one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TriggerValuesFollowAndStaticReferencesKeepTheOldValue()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            AddProbeStyle(application.Resources);
            application.Resources.MergedDictionaries[0][StaticKey] = Brushes.Red;
            application.Resources.MergedDictionaries[0][DynamicKey] = Brushes.Red;
            var host = new StackPanel();
            var probe = new FluentSwitchProbe { IsEnabled = false };
            _ = host.Children.Add(probe);
            var staticBorder = new Border { Background = (Brush)application.FindResource(StaticKey) };
            var dynamicBorder = new Border();
            dynamicBorder.SetResourceReference(Border.BackgroundProperty, DynamicKey);
            _ = host.Children.Add(staticBorder);
            _ = host.Children.Add(dynamicBorder);
            Expand(host);
            var light = ((SolidColorBrush)probe.Foreground).Color;
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            application.Resources.MergedDictionaries[0][StaticKey] = Brushes.Blue;
            application.Resources.MergedDictionaries[0][DynamicKey] = Brushes.Blue;
            var dark = ((SolidColorBrush)probe.Foreground).Color;
            var expected = ((SolidColorBrush)application.Resources.MergedDictionaries[0][FluentSwitchProbe.DisabledForegroundKey]!).Color;
            var state = (light, dark, expected, staticBorder.Background, dynamicBorder.Background);
            application.Shutdown();
            return state;
        });
        await Assert.That(result.light).IsNotEqualTo(result.dark);
        await Assert.That(result.dark).IsEqualTo(result.expected);
        await Assert.That(result.Item4).IsEqualTo(Brushes.Red);
        await Assert.That(result.Item5).IsEqualTo(Brushes.Blue);
    }

    /// <summary>A switch of the mode of the application sets the dark mode and the backdrop of each window once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationSwitchCallsThePlatformOncePerWindow()
    {
        var result = await OnOwner(static () =>
        {
            var darkModes = new List<bool>();
            var backdrops = new List<string>();
            FluentThemeAccess.SetPlatform(
                (_, name) =>
                {
                    backdrops.Add(name);
                    return true;
                },
                static name => name == "MainWindow",
                (_, dark) =>
                {
                    darkModes.Add(dark);
                    return true;
                });
            try
            {
                var application = new Application();
                FluentThemeAccess.Activate(application);
                FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
                var window = new Window();
                FluentThemeAccess.Register(application, window);
                FluentThemeAccess.ApplyStyle(window);
                darkModes.Clear();
                backdrops.Clear();
                FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
                var state = (darkModes.ToArray(), backdrops.Count);
                application.Shutdown();
                return state;
            }
            finally
            {
                FluentThemeAccess.SetPlatform(null, null, null);
            }
        });
        await Assert.That(result.Item1.Length).IsEqualTo(1);
        await Assert.That(result.Item1[0]).IsTrue();
        await Assert.That(result.Count).IsEqualTo(1);
    }

    /// <summary>A switch of the mode of a window sets the dark mode and the backdrop of the window once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowSwitchCallsThePlatformOnce()
    {
        var result = await OnOwner(static () =>
        {
            var darkModes = new List<bool>();
            var backdrops = new List<string>();
            FluentThemeAccess.SetPlatform(
                (_, name) =>
                {
                    backdrops.Add(name);
                    return true;
                },
                static name => name == "MainWindow",
                (_, dark) =>
                {
                    darkModes.Add(dark);
                    return true;
                });
            try
            {
                var application = new Application();
                FluentThemeAccess.Activate(application);
                var window = new Window();
                FluentThemeAccess.Register(application, window);
                FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Light));
                darkModes.Clear();
                backdrops.Clear();
                FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Dark));
                var state = (darkModes.ToArray(), backdrops.Count);
                application.Shutdown();
                return state;
            }
            finally
            {
                FluentThemeAccess.SetPlatform(null, null, null);
            }
        });
        await Assert.That(result.Item1.Length).IsEqualTo(1);
        await Assert.That(result.Item1[0]).IsTrue();
        await Assert.That(result.Count).IsEqualTo(1);
    }

    /// <summary>Adds the implicit style of the probe after the theme dictionary, so the style reads the theme through dynamic references.</summary>
    /// <param name="resources">The resources.</param>
    private static void AddProbeStyle(ResourceDictionary resources) => resources[typeof(FluentSwitchProbe)] = FluentSwitchProbe.CreateStyle();

    /// <summary>Builds a tree of buttons, text boxes, a list box and a templated custom control.</summary>
    /// <returns>The root.</returns>
    private static StackPanel BuildTree()
    {
        var root = new StackPanel();
        _ = root.Children.Add(new Button { Content = "one" });
        _ = root.Children.Add(new Button { Content = "two", IsEnabled = false });
        _ = root.Children.Add(new TextBox());
        _ = root.Children.Add(new CheckBox { Content = "check" });
        var list = new ListBox();
        for (var index = 0; index < ItemCount; index++)
        {
            _ = list.Items.Add(new ListBoxItem { Content = "item" });
        }

        _ = root.Children.Add(list);
        _ = root.Children.Add(new FluentSwitchProbe());
        _ = root.Children.Add(new FluentSwitchProbe { IsEnabled = false });
        return root;
    }

    /// <summary>Applies the templates of a tree, and of the trees its templates create.</summary>
    /// <param name="root">The root.</param>
    private static void Expand(DependencyObject root)
    {
        if (root is Control control)
        {
            _ = control.ApplyTemplate();
        }

        if (root is not Visual)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            Expand(VisualTreeHelper.GetChild(root, index));
        }
    }

    /// <summary>Lists the brushes that a tree shows.</summary>
    /// <param name="root">The root.</param>
    /// <returns>One line for each brush, with the path of its element.</returns>
    private static string Snapshot(DependencyObject root)
    {
        var builder = new StringBuilder();
        Describe(root, string.Empty, builder);
        return builder.ToString();
    }

    /// <summary>Describes an element and its visual children.</summary>
    /// <param name="element">The element.</param>
    /// <param name="path">The path of the element.</param>
    /// <param name="builder">The destination.</param>
    private static void Describe(DependencyObject element, string path, StringBuilder builder)
    {
        var name = $"{path}/{element.GetType().Name}";
        Append(builder, name, "Background", element, Control.BackgroundProperty, Border.BackgroundProperty, Panel.BackgroundProperty);
        Append(builder, name, "Border", element, Control.BorderBrushProperty, Border.BorderBrushProperty);
        Append(builder, name, "Foreground", element, Control.ForegroundProperty, TextBlock.ForegroundProperty);
        Append(builder, name, "Fill", element, Shape.FillProperty);
        Append(builder, name, "Stroke", element, Shape.StrokeProperty);
        if (element is not Visual)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var index = 0; index < count; index++)
        {
            Describe(VisualTreeHelper.GetChild(element, index), $"{name}[{index}]", builder);
        }
    }

    /// <summary>Appends the first property of a list that the element owns.</summary>
    /// <param name="builder">The destination.</param>
    /// <param name="name">The path of the element.</param>
    /// <param name="label">The label of the line.</param>
    /// <param name="element">The element.</param>
    /// <param name="properties">The candidate properties.</param>
    private static void Append(StringBuilder builder, string name, string label, DependencyObject element, params DependencyProperty[] properties)
    {
        foreach (var property in properties)
        {
            if (!property.OwnerType.IsInstanceOfType(element))
            {
                continue;
            }

            var value = element.GetValue(property);
            var text = value is SolidColorBrush solid ? solid.Color.ToString(CultureInfo.InvariantCulture) : value?.GetType().Name ?? "null";
            _ = builder.Append(name).Append(' ').Append(label).Append('=').Append(text).Append('\n');
            return;
        }
    }

    /// <summary>Runs an action on a new thread with no application, as each test needs the thread of its own application.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>The result of the action.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        T? result = default;
        ExceptionDispatchInfo? failure = null;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }

        if (owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            current.SetValue(null, previous);
        }
        else
        {
            failure ??= ExceptionDispatchInfo.Capture(new TimeoutException("The owner of the test did not finish."));
        }

        failure?.Throw();
        return result!;
    }

    /// <summary>A color source with a preference and no colors.</summary>
    private sealed class PreferenceSource : ISystemColorSource
    {
        /// <inheritdoc/>
        public bool? PrefersLightColors { get; set; }

        /// <inheritdoc/>
        public bool TryGetColor(string name, out Color color)
        {
            color = default;
            return false;
        }
    }
}
