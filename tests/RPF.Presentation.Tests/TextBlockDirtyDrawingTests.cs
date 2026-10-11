// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Documents;
#if NATIVE_WPF
using System.Windows.Media.Imaging;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks retained native drawing before and after text layout accepts dirty content and appearance.</summary>
[NotInParallel]
public sealed class TextBlockDirtyDrawingTests
{
    /// <summary>The original native font size.</summary>
    private const double InitialFontSize = 12;

    /// <summary>The replacement native font size.</summary>
    private const double ChangedFontSize = 20;

    /// <summary>The viewport shared by native and portable drawing.</summary>
    private static readonly Size Viewport = new(100, 80);

    /// <summary>The accepted inset around text content.</summary>
    private static readonly Thickness Insets = new(5, 7, 11, 13);

    /// <summary>Records complete semantic native drawing traces, independently of platform glyph metrics.</summary>
    private static readonly (string Action, string Expected)[] NativeCases =
    [
        ("append", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=ABZ;colors=#FF000000;sizes=12;fills=
"""),
        ("remove", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=A;colors=#FF000000;sizes=12;fills=
"""),
        ("foreground", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=AB;colors=#FF0000FF;sizes=12;fills=
"""),
        ("font", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=AB;colors=#FF000000;sizes=20;fills=
"""),
        ("background", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=AB;colors=#FF000000;sizes=12;fills=#FF0000FF
"""),
        ("effect-add", """
initial:text=AB;colors=#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FF000000;sizes=12;fills=
layout:text=AB;colors=#FFFF0000,#FF000000;sizes=12;fills=
"""),
        ("effect-mutate", """
initial:text=AB;colors=#FFFF0000,#FF000000;sizes=12;fills=
dirty:text=AB;colors=#FFFF0000,#FF000000;sizes=12;fills=
layout:text=AB;colors=#FF0000FF,#FF000000;sizes=12;fills=
"""),
    ];

    /// <summary>Gets native content, style and effect drawing cases.</summary>
    /// <returns>The complete semantic drawing traces.</returns>
    public static IEnumerable<(string Action, string Expected)> Cases() => NativeCases;

    /// <summary>Retains prior drawing until layout accepts changed content or appearance.</summary>
    /// <param name="action">The content or formatting mutation.</param>
    /// <param name="expected">The native drawing before and after layout.</param>
    /// <returns>The asynchronous native trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task DirtyDrawingMatchesNative(string action, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(Observe(action));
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
        await Assert.That(await completion.Task).IsEqualTo(expected);
    }

    /// <summary>Records the actual retained drawing without testing unrelated layout validity metadata.</summary>
    /// <param name="action">The text, brush, font or effect mutation.</param>
    /// <returns>The complete ordered semantic drawing observations.</returns>
    private static string Observe(string action)
    {
#if !NATIVE_WPF
        var previous = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
        try
        {
            return ObserveCore(action);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
#else
        return ObserveCore(action);
#endif
    }

    /// <summary>Captures initial, dirty and accepted-layout drawings.</summary>
    /// <param name="action">The content or appearance mutation.</param>
    /// <returns>The complete drawing observations.</returns>
    private static string ObserveCore(string action)
    {
        var run = new Run("AB");
        var target = new TextBlock(run) { FontSize = InitialFontSize, Foreground = Brushes.Black, Padding = Insets };
        var effect = new TextEffect { PositionStart = 1, PositionCount = 1, Foreground = Brushes.Red };
        if (action == "effect-mutate")
        {
            run.TextEffects.Add(effect);
        }

        Layout(target);
        List<string> trace = [CaptureDrawing(target, "initial")];
        Change(target, run, effect, action);
        trace.Add(CaptureDrawing(target, "dirty"));
        Layout(target);
        trace.Add(CaptureDrawing(target, "layout"));
        return string.Join('\n', trace);
    }

    /// <summary>Applies a single concrete content or appearance change.</summary>
    /// <param name="target">The arranged text host.</param>
    /// <param name="run">The original text run.</param>
    /// <param name="effect">The native symbol-aware text effect.</param>
    /// <param name="action">The requested mutation.</param>
    private static void Change(TextBlock target, Run run, TextEffect effect, string action)
    {
        if (action == "append")
        {
            target.Inlines.Add(new Run("Z"));
            return;
        }

        if (action == "remove")
        {
            run.Text = "A";
            return;
        }

        if (action == "foreground")
        {
            target.Foreground = Brushes.Blue;
            return;
        }

        if (action == "font")
        {
            target.FontSize = ChangedFontSize;
            return;
        }

        if (action == "background")
        {
            target.Background = Brushes.Blue;
            return;
        }

        if (action == "effect-add")
        {
            run.TextEffects.Add(effect);
            return;
        }

        effect.Foreground = Brushes.Blue;
    }

    /// <summary>Accepts formatting before capturing the next drawing snapshot.</summary>
    /// <param name="target">The text host.</param>
    private static void Layout(TextBlock target)
    {
        target.Measure(Viewport);
        target.Arrange(new(default(Point), Viewport));
    }

    /// <summary>Records glyph text, foregrounds, font sizes and host fills in painting order.</summary>
    /// <param name="target">The text host.</param>
    /// <param name="label">The observation boundary.</param>
    /// <returns>The exact semantic drawing record.</returns>
    private static string CaptureDrawing(TextBlock target, string label)
    {
        var snapshot = new DrawingSnapshot();
#if NATIVE_WPF
        new RenderTargetBitmap(150, 100, 96, 96, PixelFormats.Pbgra32).Render(target);
        snapshot.Read(VisualTreeHelper.GetDrawing(target));
#else
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                snapshot.AddText(text.Text.Text, text.Text.Foreground, text.Text.FontSize);
            }
            else if (command is RectangleDrawCommand rectangle && rectangle.Brush is not null)
            {
                snapshot.AddFill(rectangle.Brush);
            }
        }
#endif
        return snapshot.Format(label);
    }

    /// <summary>Collects semantic drawing independently of native font advances.</summary>
    private sealed class DrawingSnapshot
    {
        /// <summary>The ordered glyph content.</summary>
        private readonly List<string> _text = [];

        /// <summary>The ordered foreground colors.</summary>
        private readonly List<string> _colors = [];

        /// <summary>The ordered font sizes.</summary>
        private readonly List<double> _sizes = [];

        /// <summary>The ordered host fills.</summary>
        private readonly List<string> _fills = [];

        /// <summary>Captures one actual glyph run or portable text command.</summary>
        /// <param name="text">The actual rendered text.</param>
        /// <param name="foreground">The glyph brush.</param>
        /// <param name="size">The glyph font size.</param>
        public void AddText(string text, Brush foreground, double size)
        {
            _text.Add(text);
            var color = ColorOf(foreground);
            if (!_colors.Contains(color))
            {
                _colors.Add(color);
            }

            if (_sizes.Contains(size))
            {
                return;
            }

            _sizes.Add(size);
        }

        /// <summary>Captures one painted host fill.</summary>
        /// <param name="brush">The actual fill brush.</param>
        public void AddFill(Brush brush)
        {
            var color = ColorOf(brush);
            if (_fills.Contains(color))
            {
                return;
            }

            _fills.Add(color);
        }

        /// <summary>Formats painting-order observations with adjacent equivalent resources combined.</summary>
        /// <param name="label">The observation boundary.</param>
        /// <returns>The exact semantic drawing record.</returns>
        public string Format(string label)
        {
            var colors = string.Join(',', _colors);
            var sizes = string.Join(',', _sizes);
            var fills = string.Join(',', _fills);
            return $"{label}:text={string.Concat(_text)};colors={colors};sizes={sizes};fills={fills}";
        }

#if NATIVE_WPF
        /// <summary>Reads the actual native retained drawing hierarchy.</summary>
        /// <param name="drawing">The native drawing.</param>
        public void Read(Drawing? drawing)
        {
            if (drawing is DrawingGroup group)
            {
                foreach (var child in group.Children)
                {
                    Read(child);
                }
            }
            else if (drawing is GlyphRunDrawing glyph)
            {
                AddText(new string(glyph.GlyphRun.Characters?.ToArray() ?? []), glyph.ForegroundBrush, glyph.GlyphRun.FontRenderingEmSize);
            }
            else if (drawing is GeometryDrawing geometry && geometry.Brush is not null)
            {
                AddFill(geometry.Brush);
            }
        }
#endif
        /// <summary>Formats solid brush colors without backend-specific brush descriptions.</summary>
        /// <param name="brush">The painted brush.</param>
        /// <returns>The native hexadecimal color.</returns>
        private static string ColorOf(Brush brush) => brush is SolidColorBrush solid
            ? solid.Color.ToString(CultureInfo.InvariantCulture)
            : brush.ToString(CultureInfo.InvariantCulture)!;
    }

#if !NATIVE_WPF
    /// <summary>Provides deterministic advances while retaining actual text drawing commands.</summary>
    private sealed class FixedMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
#endif
}
