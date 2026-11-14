// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the high contrast system parameter follows the desktop and tells its listeners, its resource key and the triggers that bind to it.</summary>
[NotInParallel]
public sealed class SystemHighContrastTests
{
    /// <summary>The environment variable that overrides the GTK theme.</summary>
    private const string ThemeVariable = "GTK_THEME";

    /// <summary>Verifies the parameter follows its source, and its change is announced once, by name and without a sender.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterFollowsItsSourceAndAnnouncesTheChange()
    {
        var source = new FakeSource();
        List<(object? Sender, string? Name)> changes = [];
        void OnChanged(object? sender, PropertyChangedEventArgs e) => changes.Add((sender, e.PropertyName));
        bool off;
        bool on;
        int announced;
        object? resource;
        try
        {
            PresentationRuntime.HighContrastSource = source;
            SystemParameters.StaticPropertyChanged += OnChanged;
            off = SystemParameters.HighContrast;
            source.IsHighContrast = true;
            PresentationRuntime.NotifySystemSettingsChanged();
            PresentationRuntime.NotifySystemSettingsChanged();
            on = SystemParameters.HighContrast;
            announced = changes.Count;
            resource = new Border().TryFindResource(SystemParameters.HighContrastKey);
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.HighContrastSource = null;
        }

        await Assert.That(off).IsFalse();
        await Assert.That(on).IsTrue();
        await Assert.That(announced).IsEqualTo(1);
        await Assert.That(changes[0].Sender).IsNull();
        await Assert.That(changes[0].Name).IsEqualTo(nameof(SystemParameters.HighContrast));
        await Assert.That(resource is true).IsTrue();
    }

    /// <summary>Verifies an expired getter read cannot consume the change intended for settings listeners.</summary>
    /// <param name="initialValue">The setting before the getter observes its opposite.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExpiredGetterPreservesTheNextNotification(bool initialValue)
    {
        const long maximumCacheAge = 1000;
        var source = new FakeSource { IsHighContrast = initialValue };
        var readAt = typeof(SystemParameters).Assembly.GetType("System.Windows.SystemHighContrast", throwOnError: true)!
            .GetField("_readAt", BindingFlags.Static | BindingFlags.NonPublic)!;
        var changes = 0;
        bool observed;
        bool deliveredValue = initialValue;
        void OnChanged(object? _, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SystemParameters.HighContrast))
            {
                return;
            }

            changes++;
            deliveredValue = SystemParameters.HighContrast;
            PresentationRuntime.NotifySystemSettingsChanged();
        }

        try
        {
            PresentationRuntime.HighContrastSource = source;
            source.IsHighContrast = !initialValue;
            readAt.SetValue(null, Environment.TickCount64 - maximumCacheAge);
            observed = SystemParameters.HighContrast;

            // Subscribe after the read so the polling timer cannot consume the transition under test.
            SystemParameters.StaticPropertyChanged += OnChanged;
            PresentationRuntime.NotifySystemSettingsChanged();
            PresentationRuntime.NotifySystemSettingsChanged();
        }
        finally
        {
            SystemParameters.StaticPropertyChanged -= OnChanged;
            PresentationRuntime.HighContrastSource = null;
        }

        await Assert.That(observed).IsEqualTo(!initialValue);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(deliveredValue).IsEqualTo(!initialValue);
    }

    /// <summary>Verifies a trigger of a style that binds to the parameter becomes active and inactive with it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerFollowsTheParameter()
    {
        var binding = (Binding)typeof(SystemParameters).Assembly
            .GetType("System.Windows.SystemParametersProxy", throwOnError: true)!
            .GetMethod("CreateHighContrastBinding", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, null)!;
        var style = new Style(typeof(Border));
        var highContrast = new DataTrigger { Binding = binding, Value = true };
        highContrast.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Black));
        style.Triggers.Add(highContrast);
        var source = new FakeSource();
        Brush? normal;
        Brush? contrasted;
        Brush? restored;
        try
        {
            PresentationRuntime.HighContrastSource = source;
            var border = new Border { Style = style };
            normal = border.Background;
            source.IsHighContrast = true;
            PresentationRuntime.NotifySystemSettingsChanged();
            contrasted = border.Background;
            source.IsHighContrast = false;
            PresentationRuntime.NotifySystemSettingsChanged();
            restored = border.Background;
        }
        finally
        {
            PresentationRuntime.HighContrastSource = null;
        }

        await Assert.That(normal).IsNull();
        await Assert.That(contrasted).IsSameReferenceAs(Brushes.Black);
        await Assert.That(restored).IsNull();
    }

    /// <summary>Verifies the desktop is read without a source: on Linux a high contrast GTK theme forced through the environment turns the parameter on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesktopSettingIsRead()
    {
        var previous = Environment.GetEnvironmentVariable(ThemeVariable);
        bool forced;
        try
        {
            PresentationRuntime.HighContrastSource = null;
            Environment.SetEnvironmentVariable(ThemeVariable, "HighContrastInverse");
            PresentationRuntime.NotifySystemSettingsChanged();
            forced = SystemParameters.HighContrast;
        }
        finally
        {
            Environment.SetEnvironmentVariable(ThemeVariable, previous);
            PresentationRuntime.NotifySystemSettingsChanged();
        }

        // Only the Linux source looks at the GTK theme; the other desktops answer with their own setting.
        await Assert.That(forced || !OperatingSystem.IsLinux()).IsTrue();
    }

    /// <summary>A source whose setting a test switches.</summary>
    private sealed class FakeSource : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast { get; set; }
    }
}
#endif
