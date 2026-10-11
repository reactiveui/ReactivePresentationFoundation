// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
#if !NATIVE_WPF
using System.Windows.Media;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks detached layout initialization boundaries against native WPF.</summary>
[NotInParallel]
public sealed class FrameworkDetachedLayoutInitializationTests
{
    /// <summary>The bounded extent used by each public layout pass.</summary>
    private const double LayoutExtent = 400;

    /// <summary>The bounded owner-thread observation deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>Measurement and arrangement alone do not initialize a detached element.</summary>
    /// <param name="kind">The element implementation.</param>
    /// <param name="collapsed">Whether layout takes the collapsed path.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("FrameworkElement", false)]
    [Arguments("FrameworkElement", true)]
    [Arguments("Control", false)]
    [Arguments("Button", false)]
    [Arguments("StackPanel", false)]
    [Arguments("Border", false)]
    [Arguments("ContentControl", false)]
    [Arguments("Calendar", false)]
    [Arguments("Calendar", true)]
    [Arguments("DatePicker", false)]
    [Arguments("DatePicker", true)]
    public async Task DetachedLayoutDoesNotInitialize(string kind, bool collapsed)
    {
        var result = Observe(() =>
        {
            var element = Create(kind);
            element.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            var initialized = 0;
            element.Initialized += (_, _) => initialized++;
            Layout(element);
            Layout(element);
            return (element.IsInitialized, Calls: initialized);
        });
        await Assert.That(result.IsInitialized).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(0);
    }

    /// <summary>An explicit boundary after detached layout still publishes the first initialized event.</summary>
    /// <param name="kind">The element implementation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("FrameworkElement")]
    [Arguments("Control")]
    [Arguments("Button")]
    [Arguments("StackPanel")]
    [Arguments("Border")]
    [Arguments("ContentControl")]
    [Arguments("Calendar")]
    [Arguments("DatePicker")]
    public async Task EndInitAfterDetachedLayoutInitializesOnce(string kind)
    {
        var result = Observe(() =>
        {
            var element = Create(kind);
            var initialized = 0;
            element.Initialized += (_, _) => initialized++;
            Layout(element);
            var before = initialized;
            element.BeginInit();
            Layout(element);
            var during = element.IsInitialized;
            element.EndInit();
            var after = element.IsInitialized;
            Layout(element);
            element.BeginInit();
            element.EndInit();
            return (Before: before, During: during, After: after, Calls: initialized);
        });
        await Assert.That(result.Before).IsEqualTo(0);
        await Assert.That(result.During).IsFalse();
        await Assert.That(result.After).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>A detached logical attachment provides the initialization boundary after prior layout.</summary>
    /// <param name="kind">The element implementation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("FrameworkElement")]
    [Arguments("Control")]
    [Arguments("Button")]
    [Arguments("StackPanel")]
    [Arguments("Border")]
    [Arguments("ContentControl")]
    [Arguments("Calendar")]
    [Arguments("DatePicker")]
    public async Task AttachmentAfterDetachedLayoutInitializesOnce(string kind)
    {
        var result = Observe(() =>
        {
            var element = Create(kind);
            var initialized = 0;
            element.Initialized += (_, _) => initialized++;
            Layout(element);
            var before = initialized;
            var parent = new StackPanel();
            _ = parent.Children.Add(element);
            var attached = element.IsInitialized;
            Layout(parent);
            parent.Children.Remove(element);
            Layout(element);
            return (Before: before, Attached: attached, Calls: initialized);
        });
        await Assert.That(result.Before).IsEqualTo(0);
        await Assert.That(result.Attached).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Raw visual ownership initializes the child while its detached owner remains uninitialized.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RawVisualAttachmentDoesNotInitializeDetachedOwner()
    {
        var result = Observe(static () =>
        {
            var owner = new RawOwner();
            var child = new FrameworkElement();
            owner.Attach(child);
            var childInitialized = child.IsInitialized;
            var beforeLayout = owner.IsInitialized;
            Layout(owner);
            var afterLayout = owner.IsInitialized;
            owner.Detach(child);
            return (Child: childInitialized, Before: beforeLayout, After: afterLayout);
        });
        await Assert.That(result.Child).IsTrue();
        await Assert.That(result.Before).IsFalse();
        await Assert.That(result.After).IsFalse();
    }

    /// <summary>Creates an empty element without introducing a logical ownership boundary.</summary>
    /// <param name="kind">The requested element kind.</param>
    /// <returns>The detached element.</returns>
    private static FrameworkElement Create(string kind) => kind switch
    {
        "FrameworkElement" => new FrameworkElement(),
        "Control" => new Control(),
        "Button" => new Button(),
        "StackPanel" => new StackPanel(),
        "Border" => new Border(),
        "ContentControl" => new ContentControl(),
        "Calendar" => new Calendar(),
        "DatePicker" => new DatePicker(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Exercises measurement, cached layout, arrangement and public layout update.</summary>
    /// <param name="element">The detached element.</param>
    private static void Layout(FrameworkElement element)
    {
        element.Measure(new(LayoutExtent, LayoutExtent));
        element.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        element.UpdateLayout();
    }

    /// <summary>Captures UI state on its owning thread and uses STA only where the host supports it.</summary>
    /// <typeparam name="T">The immutable observation.</typeparam>
    /// <param name="action">The observation callback.</param>
    /// <returns>The captured state.</returns>
    private static T Observe<T>(Func<T> action)
    {
        T? result = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
#if !NATIVE_WPF
            var previousMeasurer = TextServices.Measurer;
            TextServices.Measurer = new LayoutTextMeasurer();
#endif
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
#if !NATIVE_WPF
                TextServices.Measurer = previousMeasurer;
#endif
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Detached layout observation did not complete.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

#if !NATIVE_WPF
    /// <summary>Provides deterministic text metrics for the activated control themes.</summary>
    private sealed class LayoutTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
#endif

    /// <summary>Exposes the genuine protected visual ownership boundary.</summary>
    private sealed class RawOwner : FrameworkElement
    {
        /// <summary>Attaches the visual child.</summary>
        /// <param name="child">The child.</param>
        internal void Attach(FrameworkElement child) => AddVisualChild(child);

        /// <summary>Detaches the visual child.</summary>
        /// <param name="child">The child.</param>
        internal void Detach(FrameworkElement child) => RemoveVisualChild(child);
    }
}
