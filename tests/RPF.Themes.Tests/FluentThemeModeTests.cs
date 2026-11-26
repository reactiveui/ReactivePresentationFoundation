// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace RPF.Themes.Tests;

/// <summary>Tests that <c>Application.ThemeMode</c> and <c>Window.ThemeMode</c> load the Fluent dictionaries, switch them and follow the system.</summary>
[NotInParallel]
public sealed class FluentThemeModeTests
{
    /// <summary>The URI prefix of the theme dictionaries.</summary>
    private const string ThemePrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    /// <summary>The URI prefix of the color dictionaries.</summary>
    private const string ColorPrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Resources/Theme/";

    /// <summary>The source of the light theme dictionary.</summary>
    private const string LightFile = $"{ThemePrefix}Fluent.Light.xaml";

    /// <summary>The source of the dark theme dictionary.</summary>
    private const string DarkFile = $"{ThemePrefix}Fluent.Dark.xaml";

    /// <summary>The source of the theme dictionary without colors.</summary>
    private const string StylesFile = $"{ThemePrefix}Fluent.xaml";

    /// <summary>The source of the light color dictionary.</summary>
    private const string LightColors = $"{ColorPrefix}Light.xaml";

    /// <summary>The source of the dark color dictionary.</summary>
    private const string DarkColors = $"{ColorPrefix}Dark.xaml";

    /// <summary>The number of merged dictionaries after the theme was added to one dictionary of the application.</summary>
    private const int TwoDictionaries = 2;

    /// <summary>The name of the none theme mode.</summary>
    private const string None = "None";

    /// <summary>The name of the light theme mode.</summary>
    private const string Light = "Light";

    /// <summary>The name of the dark theme mode.</summary>
    private const string Dark = "Dark";

    /// <summary>The name of the system theme mode.</summary>
    private const string SystemMode = "System";

    /// <summary>The bounded time that the owner thread of a test has.</summary>
    private const int TimeoutSeconds = 60;

    /// <summary>The key of the background brush of a button, which the palettes define.</summary>
    private const string ButtonBackgroundKey = "ButtonBackground";

    /// <summary>Initializes the packaging URI parser before the tests construct pack URIs.</summary>
    static FluentThemeModeTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>The theme mode of an application and of a window is None by default, and the resources have no Fluent dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThemeModeIsNoneByDefault()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            var window = new Window();
            var state = (FluentThemeAccess.GetMode(application), FluentThemeAccess.GetMode(window), application.Resources.MergedDictionaries.Count, window.Resources.MergedDictionaries.Count);
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Item1).IsEqualTo(None);
        await Assert.That(result.Item2).IsEqualTo(None);
        await Assert.That(result.Item3).IsEqualTo(0);
        await Assert.That(result.Item4).IsEqualTo(0);
    }

    /// <summary>A value that is none of the four modes is refused by the application and by a window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidThemeModeIsRefused()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            var window = new Window();
            var custom = FluentThemeAccess.CustomMode("Sepia");
            var refused = (Refused(() => FluentThemeAccess.SetMode(application, custom)), Refused(() => FluentThemeAccess.SetMode(window, custom)));
            application.Shutdown();
            return refused;
        });
        await Assert.That(result.Item1).IsTrue();
        await Assert.That(result.Item2).IsTrue();
    }

    /// <summary>The light and the dark mode merge the dictionary of the theme first, with the source WPF uses, and the dark one replaces the light one.</summary>
    /// <param name="mode">The theme mode.</param>
    /// <param name="file">The file name of the dictionary.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Light, "Fluent.Light.xaml")]
    [Arguments(Dark, "Fluent.Dark.xaml")]
    public async Task ApplicationModeMergesTheThemeDictionary(string mode, string file)
    {
        var result = await OnOwner(() =>
        {
            var application = new Application();
            application.Resources.MergedDictionaries.Add(new() { ["Mine"] = 1 });
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(mode));
            var merged = application.Resources.MergedDictionaries;
            var state = (merged.Count, merged[0].Source?.ToString(), merged[0].Contains(typeof(Button)), merged[1].Contains("Mine"), FluentThemeAccess.GetMode(application));
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Count).IsEqualTo(TwoDictionaries);
        await Assert.That(result.Item2).IsEqualTo($"{ThemePrefix}{file}");
        await Assert.That(result.Item3).IsTrue();
        await Assert.That(result.Item4).IsTrue();
        await Assert.That(result.Item5).IsEqualTo(mode);
    }

    /// <summary>Changing the mode replaces the dictionary, and none removes it and leaves the dictionaries of the application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangingTheModeReplacesAndRemovesTheDictionary()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            application.Resources.MergedDictionaries.Add(new() { ["Mine"] = 1 });
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            var afterDark = (application.Resources.MergedDictionaries.Count, application.Resources.MergedDictionaries[0].Source?.ToString());
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(None));
            var afterNone = (application.Resources.MergedDictionaries.Count, application.Resources.MergedDictionaries[0].Contains("Mine"), FluentThemeAccess.GetMode(application));
            application.Shutdown();
            return (afterDark, afterNone);
        });
        await Assert.That(result.afterDark.Count).IsEqualTo(TwoDictionaries);
        await Assert.That(result.afterDark.Item2).IsEqualTo(DarkFile);
        await Assert.That(result.afterNone.Count).IsEqualTo(1);
        await Assert.That(result.afterNone.Item2).IsTrue();
        await Assert.That(result.afterNone.Item3).IsEqualTo(None);
    }

    /// <summary>The system mode merges the dictionary without colors with the color dictionary of the system theme, and follows a change of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemModeFollowsTheSystemTheme()
    {
        var result = await OnOwner(static () =>
        {
            FluentThemeAccess.SetSystemTheme(false);
            try
            {
                var application = new Application();
                FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(SystemMode));
                var first = application.Resources.MergedDictionaries[0];
                var dark = (first.Source?.ToString(), first.MergedDictionaries[0].Source?.ToString());
                FluentThemeAccess.SetSystemTheme(true);
                FluentThemeAccess.NotifySystemThemeChanged();
                var second = application.Resources.MergedDictionaries[0];
                var light = (second.Source?.ToString(), second.MergedDictionaries[0].Source?.ToString(), application.Resources.MergedDictionaries.Count);
                application.Shutdown();
                return (dark, light);
            }
            finally
            {
                FluentThemeAccess.SetSystemTheme(null);
            }
        });
        await Assert.That(result.dark.Item1).IsEqualTo(StylesFile);
        await Assert.That(result.dark.Item2).IsEqualTo(DarkColors);
        await Assert.That(result.light.Item1).IsEqualTo(StylesFile);
        await Assert.That(result.light.Item2).IsEqualTo(LightColors);
        await Assert.That(result.light.Count).IsEqualTo(1);
    }

    /// <summary>A Fluent dictionary that the application merges by hand sets the theme mode, and removing it sets none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MergingTheDictionaryByHandSetsTheMode()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            var dictionary = new ResourceDictionary { Source = new(DarkFile, UriKind.Absolute) };
            application.Resources.MergedDictionaries.Add(dictionary);
            var merged = FluentThemeAccess.GetMode(application);
            application.Resources.MergedDictionaries.Clear();
            var removed = FluentThemeAccess.GetMode(application);
            application.Shutdown();
            return (merged, removed);
        });
        await Assert.That(result.merged).IsEqualTo(Dark);
        await Assert.That(result.removed).IsEqualTo(None);
    }

    /// <summary>A theme mode set before the resources are assigned survives the assignment, as it does when the XAML of an application sets both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThemeModeSurvivesTheAssignmentOfTheResources()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            application.Resources = new() { ["Mine"] = 1 };
            var merged = application.Resources.MergedDictionaries;
            var state = (merged.Count, Source: merged[0].Source?.ToString(), HasMine: application.Resources.Contains("Mine"), Mode: FluentThemeAccess.GetMode(application));
            application.Shutdown();
            return state;
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Source).IsEqualTo(DarkFile);
        await Assert.That(result.HasMine).IsTrue();
        await Assert.That(result.Mode).IsEqualTo(Dark);
    }

    /// <summary>A window with a theme mode of its own merges the dictionary into its resources and leaves the application alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowModeMergesTheDictionaryIntoTheWindowResources()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            var window = new Window();
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Dark));
            var windowMerged = window.Resources.MergedDictionaries;
            var state = (WindowCount: windowMerged.Count, Source: windowMerged[0].Source?.ToString(),
                ApplicationCount: application.Resources.MergedDictionaries.Count, Mode: FluentThemeAccess.GetMode(window));
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(None));
            var removed = (windowMerged.Count, Mode: FluentThemeAccess.GetMode(window));
            application.Shutdown();
            return (state, removed);
        });
        await Assert.That(result.state.WindowCount).IsEqualTo(1);
        await Assert.That(result.state.Source).IsEqualTo(DarkFile);
        await Assert.That(result.state.ApplicationCount).IsEqualTo(0);
        await Assert.That(result.state.Mode).IsEqualTo(Dark);
        await Assert.That(result.removed.Count).IsEqualTo(0);
        await Assert.That(result.removed.Mode).IsEqualTo(None);
    }

    /// <summary>A window whose resources are assigned after its theme mode gets the dictionary, and a window dictionary that is merged by hand sets the mode.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowResourcesKeepTheModeInSync()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            var window = new Window();
            FluentThemeAccess.SetMode(window, FluentThemeAccess.Mode(Light));
            window.Resources = new() { ["Mine"] = 1 };
            var assigned = (window.Resources.MergedDictionaries.Count, window.Resources.MergedDictionaries[0].Source?.ToString());
            var other = new Window();
            other.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new(DarkFile, UriKind.Absolute) });
            var merged = FluentThemeAccess.GetMode(other);
            application.Shutdown();
            return (assigned, merged);
        });
        await Assert.That(result.assigned.Count).IsEqualTo(1);
        await Assert.That(result.assigned.Item2).IsEqualTo(LightFile);
        await Assert.That(result.merged).IsEqualTo(Dark);
    }

    /// <summary>A window of an application with a theme mode gets the window style of the theme, with the dark mode of the platform for the dark theme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowGetsTheWindowStyleAndThePlatformAppearance()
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
                FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
                var window = new Window();
                FluentThemeAccess.Register(application, window);
                FluentThemeAccess.ApplyStyle(window);
                var state = (window.Style is not null, window.Style?.TargetType == typeof(Window), darkModes.ToArray(), backdrops.ToArray());
                application.Shutdown();
                return state;
            }
            finally
            {
                FluentThemeAccess.SetPlatform(null, null, null);
            }
        });
        await Assert.That(result.Item1).IsTrue();
        await Assert.That(result.Item2).IsTrue();
        await Assert.That(result.Item3.Length).IsGreaterThan(0);
        await Assert.That(result.Item3[^1]).IsTrue();
        await Assert.That(result.Item4[^1]).IsEqualTo("MainWindow");
    }

    /// <summary>Without handlers of the platform, the style of the window is applied and nothing else happens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutAPlatformOnlyTheStyleIsApplied()
    {
        var result = await OnOwner(static () =>
        {
            FluentThemeAccess.SetPlatform(null, null, null);
            var application = new Application();
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            var window = new Window();
            FluentThemeAccess.ApplyStyle(window);
            var state = window.Style is not null;
            application.Shutdown();
            return state;
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>A button of the application takes the colors of the light dictionary and then of the dark one when the mode changes.</summary>
    /// <remarks>The test reads the background of the button; the border of its template is bound to it, and a change of the merged dictionaries does not reach that binding.</remarks>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlsFollowTheModeOfTheApplication()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            FluentThemeAccess.Activate(application);
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Light));
            var button = new Button();
            var host = new StackPanel();
            _ = host.Children.Add(button);
            _ = button.ApplyTemplate();
            var light = ((SolidColorBrush)button.Background!).Color;
            FluentThemeAccess.SetMode(application, FluentThemeAccess.Mode(Dark));
            var dark = ((SolidColorBrush)button.Background!).Color;
            var expected = ((SolidColorBrush)application.Resources.MergedDictionaries[0][ButtonBackgroundKey]!).Color;
            application.Shutdown();
            return (light, dark, expected);
        });
        await Assert.That(result.light).IsNotEqualTo(result.dark);
        await Assert.That(result.dark).IsEqualTo(result.expected);
    }

    /// <summary>Checks that an action throws an argument exception.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether it threw.</returns>
    private static bool Refused(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentException)
        {
            return true;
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
}
