// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks per-instance theme template activation against the native Calendar lifecycle.</summary>
public sealed class DeferredControlThemeTests
{
    /// <summary>The bounded control layout extent.</summary>
    private const double LayoutExtent = 400;

    /// <summary>The owner-thread observation deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>Detached reads, template application and measurement do not activate a theme template.</summary>
    /// <param name="kind">The control whose untouched default state is observed.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Probe")]
    [Arguments("Calendar")]
    [Arguments("DatePicker")]
    public async Task DetachedControlRetainsDefaultTemplate(string kind)
    {
        var result = Observe(() =>
        {
            Control control = kind switch
            {
                "Calendar" => new Calendar(),
                "DatePicker" => new DatePicker(),
                _ => new ThemeProbe(),
            };
            var initial = Snapshot(control);
            var applied = control.ApplyTemplate();
            control.Measure(new(LayoutExtent, LayoutExtent));
            return (Initial: initial, Applied: applied, After: Snapshot(control));
        });
        await Assert.That(result.Initial).IsEqualTo((true, BaseValueSource.Default, true, false));
        await Assert.That(result.Applied).IsFalse();
        await Assert.That(result.After).IsEqualTo(result.Initial);
    }

    /// <summary>The first explicit completion activates the theme before the Initialized callback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EndInitActivatesThemeBeforeInitialized()
    {
        var result = Observe(static () =>
        {
            var control = new ThemeProbe();
            var callback = (true, BaseValueSource.Default, false, false);
            control.Initialized += (_, _) => callback = Snapshot(control);
            control.BeginInit();
            var during = Snapshot(control);
            control.EndInit();
            return (During: during, Callback: callback, After: Snapshot(control), Applied: control.ApplyTemplate());
        });
        await Assert.That(result.During).IsEqualTo((true, BaseValueSource.Default, true, false));
        await Assert.That(result.Callback).IsEqualTo((false, BaseValueSource.DefaultStyle, true, true));
        await Assert.That(result.After).IsEqualTo(result.Callback);
        await Assert.That(result.Applied).IsTrue();
    }

    /// <summary>Attachment initializes the child; detaching it retains the activated theme.</summary>
    /// <param name="beginInit">Whether attachment occurs inside an explicit initialization batch.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParentAttachmentActivatesTheme(bool beginInit)
    {
        var result = Observe(() =>
        {
            var control = new ThemeProbe();
            if (beginInit)
            {
                control.BeginInit();
            }

            var parent = new StackPanel();
            _ = parent.Children.Add(control);
            var attached = Snapshot(control);
            if (beginInit)
            {
                control.EndInit();
            }

            parent.Children.Remove(control);
            return (Attached: attached, Detached: Snapshot(control));
        });
        await Assert.That(result.Attached).IsEqualTo(beginInit
            ? (true, BaseValueSource.Default, true, false)
            : (false, BaseValueSource.DefaultStyle, true, true));
        await Assert.That(result.Detached).IsEqualTo((false, BaseValueSource.DefaultStyle, true, true));
    }

    /// <summary>Explicit theme refresh activates only that instance without initializing it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UpdateDefaultStyleActivatesOnlyItsInstance()
    {
        var result = Observe(static () =>
        {
            var control = new ThemeProbe();
            var other = new ThemeProbe();
            control.UpdateDefaultStyle();
            control.UpdateDefaultStyle();
            var updated = Snapshot(control);
            control.BeginInit();
            control.EndInit();
            return (Updated: updated, Initialized: Snapshot(control), Other: Snapshot(other), Applied: control.ApplyTemplate());
        });
        await Assert.That(result.Updated).IsEqualTo((false, BaseValueSource.DefaultStyle, true, false));
        await Assert.That(result.Initialized).IsEqualTo((false, BaseValueSource.DefaultStyle, true, true));
        await Assert.That(result.Other).IsEqualTo((true, BaseValueSource.Default, true, false));
        await Assert.That(result.Applied).IsTrue();
    }

    /// <summary>A local template, including null, wins through activation and clearing reveals the theme.</summary>
    /// <param name="useNull">Whether the explicit local value is null.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LocalTemplateRetainsPrecedence(bool useNull)
    {
        var result = Observe(() =>
        {
            var control = new ThemeProbe();
            var template = useNull ? null : CreateTemplate();
            control.Template = template;
            control.UpdateDefaultStyle();
            var retained = ReferenceEquals(control.Template, template);
            var source = DependencyPropertyHelper.GetValueSource(control, Control.TemplateProperty).BaseValueSource;
            control.ClearValue(Control.TemplateProperty);
            return (Retained: retained, Source: source, Cleared: Snapshot(control));
        });
        await Assert.That(result.Retained).IsTrue();
        await Assert.That(result.Source).IsEqualTo(BaseValueSource.Local);
        await Assert.That(result.Cleared).IsEqualTo((false, BaseValueSource.DefaultStyle, true, false));
    }

    /// <summary>Resource and explicit styles retain their template precedence before and after activation.</summary>
    /// <param name="localStyle">Whether the application style is explicitly assigned.</param>
    /// <param name="useNull">Whether its template setter is null.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ApplicationStyleRetainsPrecedence(bool localStyle, bool useNull)
    {
        var result = Observe(() =>
        {
            var control = new ThemeProbe();
            var template = useNull ? null : CreateTemplate();
            var style = new Style(typeof(ThemeProbe));
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            if (localStyle)
            {
                control.Style = style;
            }
            else
            {
                control.Resources.Add(typeof(ThemeProbe), style);
            }

            var before = ReferenceEquals(control.Template, template);
            control.BeginInit();
            control.EndInit();
            var after = ReferenceEquals(control.Template, template);
            var source = DependencyPropertyHelper.GetValueSource(control, Control.TemplateProperty).BaseValueSource;
            var localUnset = ReferenceEquals(control.ReadLocalValue(Control.TemplateProperty), DependencyProperty.UnsetValue);
            control.ClearValue(FrameworkElement.StyleProperty);
            control.Resources.Clear();
            control.UpdateDefaultStyle();
            return (Before: before, After: after, Source: source, LocalUnset: localUnset, Cleared: Snapshot(control));
        });
        await Assert.That(result.Before).IsTrue();
        await Assert.That(result.After).IsTrue();
        await Assert.That(result.Source).IsEqualTo(BaseValueSource.Style);
        await Assert.That(result.LocalUnset).IsTrue();
        await Assert.That(result.Cleared).IsEqualTo((false, BaseValueSource.DefaultStyle, true, true));
    }

    /// <summary>Captures all observable producer and initialization state without applying the template.</summary>
    /// <param name="control">The observed control.</param>
    /// <returns>The compact state.</returns>
    private static (bool TemplateNull, BaseValueSource Source, bool LocalUnset, bool Initialized) Snapshot(Control control) =>
        (control.Template is null,
            DependencyPropertyHelper.GetValueSource(control, Control.TemplateProperty).BaseValueSource,
            ReferenceEquals(control.ReadLocalValue(Control.TemplateProperty), DependencyProperty.UnsetValue),
            control.IsInitialized);

    /// <summary>Creates an ordinary publicly authored template for the probe.</summary>
    /// <returns>The definition.</returns>
    private static ControlTemplate CreateTemplate() => new(typeof(ThemeProbe))
    {
        VisualTree = new(typeof(Border)),
    };

    /// <summary>Runs observations on a fresh owner thread, using STA on Windows.</summary>
    /// <typeparam name="T">The observation.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The captured result.</returns>
    private static T Observe<T>(Func<T> action)
    {
        T? result = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Theme lifecycle observation did not complete.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Uses Calendar's real native theme and an isolated RPF registration for the same lifecycle.</summary>
    private sealed class ThemeProbe : Calendar
    {
#if !NATIVE_WPF
        /// <summary>Registers an isolated test definition without changing any shipping control theme.</summary>
        static ThemeProbe()
        {
            var registry = typeof(Control).Assembly.GetType("System.Windows.Controls.DefaultControlStyle", throwOnError: true)!;
            var register = registry.GetMethod("Register", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            _ = register.Invoke(null, [typeof(ThemeProbe), null, null, null, null, CreateTemplate(), Type.Missing]);
        }
#endif
    }
}
