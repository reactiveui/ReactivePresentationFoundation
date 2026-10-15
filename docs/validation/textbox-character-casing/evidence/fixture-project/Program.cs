// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RPF.Wpf.Skia;
using SkiaSharp;
using TextCasingCard;

namespace TextCasingValidation;

/// <summary>Executes and rasterizes the actual compiler-generated reusable view.</summary>
internal static class Program
{
    /// <summary>The output raster width.</summary>
    private const int Width = 360;

    /// <summary>The output raster height.</summary>
    private const int Height = 240;

    /// <summary>The PNG encoder quality setting.</summary>
    private const int PngQuality = 100;

    /// <summary>Constructs generated editors, dispatches committed input and checks real painted results.</summary>
    private static void Main()
    {
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            CheckSample();
            new TextCasingResourceCard.ResourceCasingView().Verify();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Checks typed properties, programmatic text and all three real editor paints.</summary>
    private static void CheckSample()
    {
        var view = new TextCasingView();
        var editors = Editors(view);
        var modes = new[] { CharacterCasing.Normal, CharacterCasing.Lower, CharacterCasing.Upper };
        var expected = new[] { "Abg", "abg", "ABG" };
        if (editors.Length != modes.Length)
        {
            throw new InvalidOperationException("The generated sample did not construct three editors.");
        }

        using var before = Paint(view);
        Save(before, "sample-before.png");
        for (var index = 0; index < editors.Length; index++)
        {
            var editor = editors[index];
            if (editor.CharacterCasing != modes[index] || !editor.Text.StartsWith("Mixed", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Generated XAML did not retain typed casing or programmatic text.");
            }

            editor.SelectAll();
            editor.RaiseEvent(new TextCompositionEventArgs("Abg") { RoutedEvent = UIElement.TextInputEvent });
            if (editor.Text != expected[index])
            {
                throw new InvalidOperationException("Generated editor did not apply its input casing mode.");
            }
        }

        using var after = Paint(view);
        Save(after, "sample-after.png");
        var reference = new TextCasingView();
        var referenceEditors = Editors(reference);
        for (var index = 0; index < referenceEditors.Length; index++)
        {
            referenceEditors[index].SelectAll();
            referenceEditors[index].SelectedText = expected[index];
        }

        using var assigned = Paint(reference);
        if (!after.Bytes.AsSpan().SequenceEqual(assigned.Bytes) || before.Bytes.AsSpan().SequenceEqual(after.Bytes))
        {
            throw new InvalidOperationException("The generated sample paint did not match expected glyphs or visibly change.");
        }

        File.WriteAllText(
            "/tmp/rpf-character-casing-evidence/sample-result.txt",
            "All three typed properties and input modes passed. The actual Skia sample raster matches independently assigned expected text and differs from the initial raster.");
    }

    /// <summary>Finds the actual generated editors in the view.</summary>
    /// <param name="view">The generated view.</param>
    /// <returns>The three editors.</returns>
    private static TextBox[] Editors(TextCasingView view)
    {
        var editors = new List<TextBox>();
        foreach (var child in ((StackPanel)((Border)view.Content!).Child!).Children)
        {
            if (child is TextBox editor)
            {
                editors.Add(editor);
            }
        }

        return editors.ToArray();
    }

    /// <summary>Measures, arranges and paints a generated view with the real Skia renderer.</summary>
    /// <param name="view">The generated view.</param>
    /// <returns>The owned raster.</returns>
    private static SKBitmap Paint(TextCasingView view)
    {
        view.Measure(new(Width, Height));
        view.Arrange(new(0, 0, Width, Height));
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(view, canvas);
        return bitmap;
    }

    /// <summary>Saves the actual raster evidence.</summary>
    /// <param name="bitmap">The painted raster.</param>
    /// <param name="name">The output name.</param>
    private static void Save(SKBitmap bitmap, string name)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        using var output = File.Create(Path.Combine("/tmp/rpf-character-casing-evidence", name));
        data.SaveTo(output);
    }
}
