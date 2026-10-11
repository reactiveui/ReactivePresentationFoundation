// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies snapshot identity and live desktop resource updates.</summary>
[NotInParallel]
public sealed partial class SystemColorPaletteTests
{
    /// <summary>The maximum wait for the dedicated dispatcher test.</summary>
    private const int DispatcherWaitSeconds = 10;

    /// <summary>The Win32 COLOR_WINDOW index.</summary>
    private const int WindowColorIndex = 5;

    /// <summary>The Win32 COLOR_HIGHLIGHT index.</summary>
    private const int HighlightColorIndex = 13;

    /// <summary>A palette capture stays stable until its host explicitly publishes a change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaletteSnapshotsPreserveFrozenBrushIdentityUntilColorsChange()
    {
        var original = PresentationRuntime.SystemColorSource;
        try
        {
            var source = new PaletteSource { Window = Colors.Red };
            PresentationRuntime.SystemColorSource = source;
            var red = SystemColors.WindowBrush;
            source.Window = Colors.Blue;
            var before = SystemColors.WindowColor;
            PresentationRuntime.NotifySystemSettingsChanged();
            var blue = SystemColors.WindowBrush;
            PresentationRuntime.NotifySystemSettingsChanged();

            await Assert.That(before).IsEqualTo(Colors.Red);
            await Assert.That(red.IsFrozen).IsTrue();
            await Assert.That(red.Color).IsEqualTo(Colors.Red);
            await Assert.That(blue.Color).IsEqualTo(Colors.Blue);
            await Assert.That(blue).IsNotSameReferenceAs(red);
            await Assert.That(SystemColors.WindowBrush).IsSameReferenceAs(blue);
            await Assert.That(SystemColors.WindowBrushKey).IsSameReferenceAs(SystemColors.WindowBrushKey);
        }
        finally
        {
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>Native setting notifications refresh live resources even without a system-parameter listener.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingsRefreshDynamicResourcesAndKeepLocalOverrides()
    {
        var original = PresentationRuntime.SystemColorSource;
        SolidColorBrush? actual = null;
        Brush? overridden = null;
        Exception? error = null;
        try
        {
            var source = new PaletteSource { Window = Colors.Red };
            PresentationRuntime.SystemColorSource = source;
            var thread = new Thread(() =>
            {
                try
                {
                    var border = new Border();
                    border.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
                    var local = new Border();
                    local.Resources[SystemColors.WindowBrushKey] = Brushes.Green;
                    local.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
                    source.Window = Colors.Blue;
                    PresentationRuntime.NotifySystemSettingsChanged();
                    actual = border.Background as SolidColorBrush;
                    overridden = local.Background;
                }
                catch (Exception exception)
                {
                    error = exception;
                }
            });
            thread.Start();
            thread.Join();

            await Assert.That(error).IsNull();
            await Assert.That(actual?.Color).IsEqualTo(Colors.Blue);
            await Assert.That(overridden).IsSameReferenceAs(Brushes.Green);
        }
        finally
        {
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>Publishing from a background thread schedules target changes on the owning dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaletteChangesRefreshOnTheTargetDispatcher()
    {
        var original = PresentationRuntime.SystemColorSource;
        var source = new PaletteSource { Window = Colors.Red };
        using var ready = new ManualResetEventSlim();
        using var changed = new ManualResetEventSlim();
        Exception? error = null;
        var ownerThread = 0;
        var callbackThread = 0;
        Color result = default;
        try
        {
            PresentationRuntime.SystemColorSource = source;
            var owner = new Thread(() =>
            {
                try
                {
                    ownerThread = Environment.CurrentManagedThreadId;
                    (callbackThread, result) = RunDispatcherPaletteTarget(ready, changed);
                }
                catch (Exception exception)
                {
                    error = exception;
                    ready.Set();
                }
            });
            owner.Start();
            if (!ready.Wait(TimeSpan.FromSeconds(DispatcherWaitSeconds)))
            {
                throw new TimeoutException("The resource dispatcher did not start.");
            }

            source.Window = Colors.Blue;
            PresentationRuntime.NotifySystemSettingsChanged();
            changed.Set();
            owner.Join();

            await Assert.That(error).IsNull();
            await Assert.That(result).IsEqualTo(Colors.Blue);
            await Assert.That(callbackThread).IsEqualTo(ownerThread);
        }
        finally
        {
            changed.Set();
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>A callback that publishes a newer palette cannot leave a target on the superseded snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantPaletteNotificationKeepsTheNewestColor()
    {
        var original = PresentationRuntime.SystemColorSource;
        Color result = default;
        Exception? error = null;
        try
        {
            var source = new PaletteSource { Window = Colors.Red };
            PresentationRuntime.SystemColorSource = source;
            var owner = new Thread(() =>
            {
                try
                {
                    var border = new ObservedBorder();
                    border.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
                    var published = false;
                    border.BackgroundChanged = () =>
                    {
                        if (published)
                        {
                            return;
                        }

                        published = true;
                        source.Window = Colors.Green;
                        PresentationRuntime.NotifySystemSettingsChanged();
                    };
                    source.Window = Colors.Blue;
                    PresentationRuntime.NotifySystemSettingsChanged();
                    result = ((SolidColorBrush)border.Background!).Color;
                }
                catch (Exception exception)
                {
                    error = exception;
                }
            });
            owner.Start();
            owner.Join();
            await Assert.That(error).IsNull();
            await Assert.That(result).IsEqualTo(Colors.Green);
        }
        finally
        {
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>High contrast maps accent and inactive selection brushes to the WPF selection slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighContrastBrushesFollowWpfSelectionSemantics()
    {
        var original = PresentationRuntime.SystemColorSource;
        var contrast = PresentationRuntime.HighContrastSource;
        try
        {
            PresentationRuntime.SystemColorSource = new PaletteSource { Window = Colors.Red };
            PresentationRuntime.HighContrastSource = new ContrastSource { IsHighContrast = false };
            await Assert.That(SystemColors.InactiveSelectionHighlightBrush).IsSameReferenceAs(SystemColors.ControlBrush);
            await Assert.That(SystemColors.InactiveSelectionHighlightTextBrush).IsSameReferenceAs(SystemColors.ControlTextBrush);

            PresentationRuntime.HighContrastSource = new ContrastSource { IsHighContrast = true };
            await Assert.That(SystemColors.AccentColorBrush).IsSameReferenceAs(SystemColors.HighlightTextBrush);
            await Assert.That(SystemColors.AccentColorDark3Brush).IsSameReferenceAs(SystemColors.HighlightTextBrush);
            await Assert.That(SystemColors.InactiveSelectionHighlightBrush).IsSameReferenceAs(SystemColors.HighlightBrush);
            await Assert.That(SystemColors.InactiveSelectionHighlightTextBrush).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        }
        finally
        {
            PresentationRuntime.HighContrastSource = contrast;
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>Windows system colors follow COLORREF values rather than the light fallback palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsClassicColorsMatchGetSysColor()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var original = PresentationRuntime.SystemColorSource;
        try
        {
            PresentationRuntime.SystemColorSource = null;
            var window = NativeMethods.GetSysColor(WindowColorIndex);
            var highlight = NativeMethods.GetSysColor(HighlightColorIndex);
            await Assert.That(SystemColors.WindowColor).IsEqualTo(Color.FromRgb((byte)window, (byte)(window >> 8), (byte)(window >> 16)));
            await Assert.That(SystemColors.HighlightColor).IsEqualTo(Color.FromRgb((byte)highlight, (byte)(highlight >> 8), (byte)(highlight >> 16)));
        }
        finally
        {
            PresentationRuntime.SystemColorSource = original;
        }
    }

    /// <summary>Pumps a target until its posted palette callback has been delivered.</summary>
    /// <param name="ready">Signals target creation.</param>
    /// <param name="changed">Signals palette publication.</param>
    /// <returns>The callback thread and final color.</returns>
    private static (int CallbackThread, Color Color) RunDispatcherPaletteTarget(ManualResetEventSlim ready, ManualResetEventSlim changed)
    {
        var callbackThread = 0;
        Color result = default;
        var dispatcher = Dispatcher.CurrentDispatcher;
        var border = new ObservedBorder();
        border.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border.BackgroundChanged = () => callbackThread = Environment.CurrentManagedThreadId;
        var frame = new DispatcherFrame();
        _ = dispatcher.BeginInvoke(() =>
        {
            ready.Set();
            if (changed.Wait(TimeSpan.FromSeconds(DispatcherWaitSeconds)))
            {
                return;
            }

            throw new TimeoutException("The test palette was not published.");
        });
        _ = dispatcher.BeginInvoke(() =>
        {
            // Run after the palette notification already queued by the publisher.
            _ = dispatcher.BeginInvoke(() =>
            {
                var notifiedThread = callbackThread;
                result = ((SolidColorBrush)border.Background!).Color;
                callbackThread = notifiedThread;
                frame.Continue = false;
            });
        });
        Dispatcher.PushFrame(frame);
        return (callbackThread, result);
    }

    /// <summary>Provides the Windows color oracle.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the Windows system color.</summary>
        /// <param name="index">The COLOR index.</param>
        /// <returns>The COLORREF.</returns>
        [System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
        [System.Runtime.InteropServices.LibraryImport("user32.dll")]
        internal static partial uint GetSysColor(int index);
    }

    /// <summary>A resource target that records effective background changes.</summary>
    private sealed class ObservedBorder : Border
    {
        /// <summary>Gets or sets the callback for an effective background change.</summary>
        public Action? BackgroundChanged { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != BackgroundProperty)
            {
                return;
            }

            BackgroundChanged?.Invoke();
        }
    }

    /// <summary>A deterministic accessibility setting.</summary>
    private sealed class ContrastSource : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast { get; set; }
    }

    /// <summary>A mutable host source used to establish snapshot boundaries.</summary>
    private sealed class PaletteSource : ISystemColorSource
    {
        /// <summary>Gets or sets the next window color.</summary>
        public Color Window { get; set; }

        /// <inheritdoc/>
        public bool TryGetColor(string name, out Color color)
        {
            color = Window;
            return name == nameof(SystemColors.WindowColor);
        }
    }
}
#endif
