// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Documents;
#if NATIVE_WPF
using System.Windows.Media.Imaging;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks native drawing of retained inline child sizes without invoking child measurement.</summary>
[NotInParallel]
public sealed class TextBlockRenderChildReuseTests
{
    /// <summary>The native parent viewport.</summary>
    private static readonly Size Viewport = new(50, 60);

    /// <summary>The accepted native content insets.</summary>
    private static readonly Thickness InitialPadding = new(5, 7, 11, 13);

    /// <summary>The mutation that rendering must leave uninvoked.</summary>
    private static readonly Thickness ChangedPadding = new(2, 3, 4, 5);

    /// <summary>Draws invalidated inline objects without invoking their pending application callbacks.</summary>
    /// <param name="mutatePadding">Whether the uninvoked measurement callback would change padding.</param>
    /// <param name="warmCache">Whether drawing already recorded the accepted layout.</param>
    /// <returns>The asynchronous complete native trace assertion.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DrawingReusesAcceptedChildMeasurement(bool mutatePadding, bool warmCache)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(Observe(mutatePadding, warmCache));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo("""
measure:34,40
prepared:measures=1;valid=True
before-render:measures=1;valid=False
after-render:measures=1;valid=False;padding=5,7,11,13
""");
    }

    /// <summary>Captures the font-independent native inline-object rendering observations.</summary>
    /// <param name="mutatePadding">Whether measurement would replace the parent's padding.</param>
    /// <param name="warmCache">Whether the accepted drawing was already recorded.</param>
    /// <returns>The complete callback and validity observations.</returns>
    private static string Observe(bool mutatePadding, bool warmCache)
    {
        List<string> trace = [];
        var child = new ObservedChild(trace);
        var target = new TextBlock(new InlineUIContainer(child)) { Padding = InitialPadding };
        target.Measure(Viewport);
        target.Arrange(new(default(Point), Viewport));
        if (warmCache)
        {
            Draw(target);
        }

        trace.Add($"prepared:measures={child.Measures};valid={child.IsMeasureValid}");
        child.Measuring = () =>
        {
            trace.Add("callback");
            if (!mutatePadding)
            {
                return;
            }

            target.Padding = ChangedPadding;
        };
        child.InvalidateMeasure();
        trace.Add($"before-render:measures={child.Measures};valid={child.IsMeasureValid}");
        Draw(target);
        var padding = target.Padding;
        trace.Add($"after-render:measures={child.Measures};valid={child.IsMeasureValid};padding={padding.Left},{padding.Top},{padding.Right},{padding.Bottom}");
        return string.Join('\n', trace);
    }

    /// <summary>Records the current retained visual without requesting layout.</summary>
    /// <param name="target">The arranged text block.</param>
    private static void Draw(TextBlock target)
    {
#if NATIVE_WPF
        new RenderTargetBitmap(100, 100, 96, 96, PixelFormats.Pbgra32).Render(target);
#else
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
#endif
    }

    /// <summary>Records real framework measure calls for a fixed-size embedded object.</summary>
    /// <param name="trace">The complete ordered observations.</param>
    private sealed class ObservedChild(List<string> trace) : FrameworkElement
    {
        /// <summary>The fixed font-independent inline object size.</summary>
        private static readonly Size ChildExtent = new(18, 14);

        /// <summary>Gets the number of accepted measurement callbacks.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets or sets a callback that rendering must leave uninvoked.</summary>
        public Action? Measuring { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            trace.Add($"measure:{availableSize.Width},{availableSize.Height}");
            var callback = Measuring;
            Measuring = null;
            callback?.Invoke();
            return ChildExtent;
        }
    }
}
