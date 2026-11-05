// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Validation.VisualBrushPresentationConnection;

/// <summary>Compares presentation-state layout behavior with genuine WPF.</summary>
public sealed class BrushLayoutTests
{
    /// <summary>The fixture width.</summary>
    private const double ContentWidth = 23;

    /// <summary>The fixture height.</summary>
    private const double ContentHeight = 31;

    /// <summary>Checks manual layout of collapsed and explicitly visible windows.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task WindowCollapsedAndVisibleManualLayout()
    {
        var result = await Owner(static () =>
        {
            var collapsed = new CounterWindow();
            collapsed.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            collapsed.Arrange(new(0, 0, ContentWidth, ContentHeight));
            var visible = new VisibleCounterWindow();
            visible.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            visible.Arrange(new(0, 0, ContentWidth, ContentHeight));
            return (collapsed.Visibility, collapsed.Measures, collapsed.Arranges, VisibleMeasure: visible.Measures, VisibleArrange: visible.Arranges);
        });
        await Assert.That(result.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(result.Measures).IsEqualTo(0);
        await Assert.That(result.Arranges).IsEqualTo(0);
        await Assert.That(result.VisibleMeasure).IsEqualTo(1);
        await Assert.That(result.VisibleArrange).IsEqualTo(1);
    }

    /// <summary>Checks the collapsed Window default also bypasses brush layout.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task WindowCollapsedBrushLayout()
    {
        var result = await Owner(static () =>
        {
            var window = new CounterWindow();
            var brush = new VisualBrush(window);
            Pump();
            GC.KeepAlive(brush);
            return (window.Measures, window.Arranges);
        });
        await Assert.That(result.Measures).IsEqualTo(0);
        await Assert.That(result.Arranges).IsEqualTo(0);
    }

    /// <summary>Checks effective visibility notifications preserve valid measurement.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task EffectiveVisibilityDoesNotInvalidateMeasure()
    {
        var metadata = FrameworkElement.IsVisibleProperty.GetMetadata(typeof(FrameworkElement));
        var frameworkMetadata = metadata as FrameworkPropertyMetadata;
        await Assert.That(frameworkMetadata?.AffectsMeasure ?? false).IsFalse();
        var result = await Owner(static () =>
        {
            var element = new CounterElement();
            element.Measure(new(ContentWidth, ContentHeight));
            var before = element.IsMeasureValid;
            element.PublishVisible();
            return (before, element.IsMeasureValid, element.Measures);
        });
        await Assert.That(result.before).IsTrue();
        await Assert.That(result.IsMeasureValid).IsTrue();
        await Assert.That(result.Measures).IsEqualTo(1);
    }

    /// <summary>Drains deferred brush layout on the owner dispatcher.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Runs an isolated STA layout scenario.</summary>
    /// <typeparam name="T">The observed result.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The observations after the owner finishes.</returns>
    private static Task<T> Owner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    /// <summary>Counts Window layout callbacks without native presentation.</summary>
    private class CounterWindow : Window
    {
        /// <summary>Gets the measurement count.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets the arrangement count.</summary>
        public int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return new(ContentWidth, ContentHeight);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return arrangeBounds;
        }
    }

    /// <summary>Permits layout without publishing a native window.</summary>
    private sealed class VisibleCounterWindow : CounterWindow
    {
        /// <summary>Sets the fixture default before instance construction.</summary>
        static VisibleCounterWindow() => VisibilityProperty.OverrideMetadata(typeof(VisibleCounterWindow), new FrameworkPropertyMetadata(Visibility.Visible));
    }

    /// <summary>Exposes the native effective-visibility property notification.</summary>
    private sealed class CounterElement : FrameworkElement
    {
        /// <summary>Gets the measurement count.</summary>
        public int Measures { get; private set; }

        /// <summary>Invokes the same property callback as an effective visibility transition.</summary>
        public void PublishVisible() => OnPropertyChanged(new(IsVisibleProperty, false, true));

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return new(ContentWidth, ContentHeight);
        }
    }
}
