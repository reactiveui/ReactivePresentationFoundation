// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Documents;
#if NATIVE_WPF
using System.Windows.Media.Imaging;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks live accepted effect resources independently of later property replacements.</summary>
[NotInParallel]
public sealed class TextEffectAcceptedResourceTests
{
    /// <summary>The accepted effect translation.</summary>
    private const double InitialTranslation = 1;

    /// <summary>The changed effect translation.</summary>
    private const double ChangedTranslation = 8;

    /// <summary>The changed effect clip origin.</summary>
    private const double ChangedClipX = 6;

    /// <summary>The first rich-text symbol after paragraph and run opening edges.</summary>
    private const int FirstRichTextPosition = 2;

    /// <summary>The native viewport shared by both text hosts.</summary>
    private static readonly Size Viewport = new(120, 120);

    /// <summary>The initial native effect clip.</summary>
    private static readonly Rect InitialClip = new(3, 0, 8, 10);

    /// <summary>Retains live child mutations while keeping accepted references when a resource is replaced.</summary>
    /// <param name="resource">The effect resource being changed.</param>
    /// <param name="replace">Whether to replace the resource rather than mutate its accepted identity.</param>
    /// <param name="rich">Whether the host is a rich-text editor.</param>
    /// <param name="expected">The exact native retained resource observations.</param>
    /// <returns>The asynchronous native resource assertion.</returns>
    [Test]
    [Arguments("brush", false, false, "blue|1|3")]
    [Arguments("transform", false, false, "red|8|3")]
    [Arguments("clip", false, false, "red|1|6")]
    [Arguments("brush", true, false, "red|1|3")]
    [Arguments("transform", true, false, "red|1|3")]
    [Arguments("clip", true, false, "red|1|3")]
    [Arguments("brush", false, true, "blue|1|3")]
    [Arguments("transform", false, true, "red|8|3")]
    [Arguments("clip", false, true, "red|1|6")]
    [Arguments("brush", true, true, "red|1|3")]
    [Arguments("transform", true, true, "red|1|3")]
    [Arguments("clip", true, true, "red|1|3")]
    public async Task AcceptedResourcesMatchNative(string resource, bool replace, bool rich, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(Observe(resource, replace, rich));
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
        await Assert.That(await completion.Task).IsEqualTo($"red|1|3\n{expected}");
    }

    /// <summary>Captures drawing once, then observes the accepted resources after mutation.</summary>
    /// <param name="resource">The requested resource.</param>
    /// <param name="replace">Whether to replace the effect's resource property.</param>
    /// <param name="rich">Whether to exercise the rich-text host.</param>
    /// <returns>The native before and after observations from the same retained drawing.</returns>
    private static string Observe(string resource, bool replace, bool rich)
    {
#if !NATIVE_WPF
        var previous = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
        try
        {
            return ObserveCore(resource, replace, rich);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
#else
        return ObserveCore(resource, replace, rich);
#endif
    }

    /// <summary>Reads the actual retained resources of the native text host.</summary>
    /// <param name="resource">The resource being changed.</param>
    /// <param name="replace">Whether its property receives a new resource identity.</param>
    /// <param name="rich">Whether the host uses a flow document.</param>
    /// <returns>The complete accepted-resource trace.</returns>
    private static string ObserveCore(string resource, bool replace, bool rich)
    {
        const double FontSize = 12;
        var brush = new SolidColorBrush(Colors.Red);
        var transform = new TranslateTransform(InitialTranslation, 0);
        var clip = new RectangleGeometry(InitialClip);
        var run = new Run("AB");
        FrameworkElement target = rich
            ? new RichTextBox(new FlowDocument(new Paragraph(run))) { FontSize = FontSize, Foreground = Brushes.Black }
            : new TextBlock(run) { FontSize = FontSize, Foreground = Brushes.Black };
        run.TextEffects.Add(new(transform, brush, clip, rich ? FirstRichTextPosition : 1, 1));
        var effect = run.TextEffects[0];
        target.Measure(Viewport);
        target.Arrange(new(default(Point), Viewport));
        var drawing = RecordedResources.Capture(target);
        var before = drawing.Describe();
        Change(effect, brush, transform, clip, resource, replace);
        return $"{before}\n{drawing.Describe()}";
    }

    /// <summary>Changes an accepted resource in place or assigns its replacement.</summary>
    /// <param name="effect">The source effect.</param>
    /// <param name="brush">Its accepted brush.</param>
    /// <param name="transform">Its accepted transform.</param>
    /// <param name="clip">Its accepted clip.</param>
    /// <param name="resource">The resource to change.</param>
    /// <param name="replace">Whether to replace the resource property.</param>
    private static void Change(TextEffect effect, SolidColorBrush brush, TranslateTransform transform, RectangleGeometry clip, string resource, bool replace)
    {
        if (resource == "brush")
        {
            if (replace)
            {
                effect.Foreground = new SolidColorBrush(Colors.Blue);
                return;
            }

            brush.Color = Colors.Blue;
            return;
        }

        if (resource == "transform")
        {
            if (replace)
            {
                effect.Transform = new TranslateTransform(ChangedTranslation, 0);
                return;
            }

            transform.X = ChangedTranslation;
            return;
        }

        var changed = new Rect(ChangedClipX, InitialClip.Y, InitialClip.Width, InitialClip.Height);
        if (replace)
        {
            effect.Clip = new RectangleGeometry(changed);
            return;
        }

        clip.Rect = changed;
    }

    /// <summary>Retains references from the actual recorded drawing rather than copying resource values.</summary>
    private sealed class RecordedResources
    {
        /// <summary>The tolerance used to identify effect resources among viewport resources.</summary>
        private const double ResourceTolerance = 0.000001;

        /// <summary>The accepted foreground resource.</summary>
        private SolidColorBrush? _brush;

        /// <summary>The accepted effect transform.</summary>
        private Transform? _transform;

        /// <summary>The accepted clip geometry.</summary>
        private Geometry? _clip;

        /// <summary>Captures the actual drawing resources before their mutation.</summary>
        /// <param name="target">The arranged text host.</param>
        /// <returns>The accepted drawing resource identities.</returns>
        public static RecordedResources Capture(FrameworkElement target)
        {
            var result = new RecordedResources();
#if NATIVE_WPF
            new RenderTargetBitmap(150, 150, 96, 96, PixelFormats.Pbgra32).Render(target);
            result.ReadVisual(target);
#else
            using var drawing = new DrawingRecorder();
            if (target is RichTextBox editor)
            {
                RichTextBoxTestViews.RenderDocument(editor, drawing);
            }
            else
            {
                target.RenderDrawing(drawing);
            }

            foreach (var command in drawing.Commands)
            {
                if (command is FormattedTextDrawCommand text)
                {
                    result.CaptureBrush(text.Text.Foreground);
                }
                else if (command is TransformDrawCommand push)
                {
                    result.CaptureTransform(push.Transform);
                }
                else if (command is ClipDrawCommand clip)
                {
                    result.CaptureClip(clip.Geometry);
                }
            }
#endif
            return result;
        }

        /// <summary>Reads the current values of the original drawing resources.</summary>
        /// <returns>The exact native resource values.</returns>
        public string Describe()
        {
            var color = _brush?.Color == Colors.Red ? "red" : "missing";
            if (_brush?.Color == Colors.Blue)
            {
                color = "blue";
            }

            return $"{color}|{_transform?.Value.OffsetX}|{_clip?.Bounds.X}";
        }

#if NATIVE_WPF
        /// <summary>Visits the actual native retained document drawings.</summary>
        /// <param name="visual">The current visual.</param>
        private void ReadVisual(Visual visual)
        {
            ReadDrawing(VisualTreeHelper.GetDrawing(visual));
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
            {
                if (VisualTreeHelper.GetChild(visual, index) is Visual child)
                {
                    ReadVisual(child);
                }
            }
        }

        /// <summary>Reads retained effect resources from native drawing scopes.</summary>
        /// <param name="drawing">The current drawing scope.</param>
        private void ReadDrawing(Drawing? drawing)
        {
            if (drawing is DrawingGroup group)
            {
                CaptureTransform(group.Transform);
                CaptureClip(group.ClipGeometry);
                foreach (var child in group.Children)
                {
                    ReadDrawing(child);
                }
            }
            else if (drawing is GlyphRunDrawing glyph)
            {
                CaptureBrush(glyph.ForegroundBrush);
            }
        }
#endif
        /// <summary>Selects the effect foreground independently of other template brushes.</summary>
        /// <param name="brush">The retained glyph brush.</param>
        private void CaptureBrush(Brush? brush)
        {
            if (brush is not SolidColorBrush solid || solid.Color != Colors.Red)
            {
                return;
            }

            _brush = solid;
        }

        /// <summary>Selects the effect translation independently of document viewport transforms.</summary>
        /// <param name="transform">The retained transform.</param>
        private void CaptureTransform(Transform? transform)
        {
            if (transform is null || Math.Abs(transform.Value.OffsetX - InitialTranslation) > ResourceTolerance)
            {
                return;
            }

            _transform = transform;
        }

        /// <summary>Selects the effect geometry independently of document viewport clips.</summary>
        /// <param name="clip">The retained geometry.</param>
        private void CaptureClip(Geometry? clip)
        {
            if (clip is null || Math.Abs(clip.Bounds.X - InitialClip.X) > ResourceTolerance)
            {
                return;
            }

            _clip = clip;
        }
    }

#if !NATIVE_WPF
    /// <summary>Provides deterministic text advances for the portable drawing commands.</summary>
    private sealed class FixedMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
#endif
}
