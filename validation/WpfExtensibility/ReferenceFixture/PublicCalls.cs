// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfExtensibilityFixture;

/// <summary>Executes genuine-reference derived types through real existing constructors and behavior.</summary>
public static class PublicCalls
{
    /// <summary>The real host success marker.</summary>
    private const int Success = 31;

    /// <summary>The actual public family source.</summary>
    private const string FamilySource = "Arial";

    /// <summary>The actual image width.</summary>
    private const double ImageWidth = 13;

    /// <summary>The actual image height.</summary>
    private const double ImageHeight = 17;

    /// <summary>The retained drawing width.</summary>
    private const double DrawingWidth = 7;

    /// <summary>The retained drawing height.</summary>
    private const double DrawingHeight = 9;

    /// <summary>Checks a genuine DataTemplate subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedDataTemplate()
    {
        var value = new DerivedDataTemplate { DataType = typeof(string) };
        return ReferenceEquals(value.DataType, typeof(string)) ? Success : 1;
    }

    /// <summary>Checks a genuine DataTrigger subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedDataTrigger()
    {
        var expected = new object();
        var value = new DerivedDataTrigger { Value = expected };
        return ReferenceEquals(value.Value, expected) ? Success : 1;
    }

    /// <summary>Checks a genuine Trigger subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedTrigger()
    {
        var expected = new object();
        var value = new DerivedTrigger { Value = expected };
        return ReferenceEquals(value.Value, expected) ? Success : 1;
    }

    /// <summary>Checks a genuine ControlTemplate subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedControlTemplate()
    {
        var value = new DerivedControlTemplate { TargetType = typeof(Border) };
        return value.TargetType == typeof(Border) ? Success : 1;
    }

    /// <summary>Checks a genuine Image subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedImage()
    {
        var value = new DerivedImage { Width = ImageWidth, Height = ImageHeight };
        value.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        value.Arrange(new(0, 0, ImageWidth, ImageHeight));
        return value.RenderSize == new Size(ImageWidth, ImageHeight) ? Success : 1;
    }

    /// <summary>Checks a genuine FontFamily subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedFontFamily()
    {
        var value = new DerivedFontFamily(FamilySource);
        return value.Source == FamilySource ? Success : 1;
    }

    /// <summary>Checks a genuine Typeface subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedTypeface()
    {
        var value = new DerivedTypeface(FamilySource);
        return value.FontFamily.Source == FamilySource ? Success : 1;
    }

    /// <summary>Checks a genuine DrawingVisual subclass through actual inherited behavior.</summary>
    /// <returns>The success marker when the actual operations complete coherently.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeDerivedDrawingVisual()
    {
        var value = new DerivedDrawingVisual();
        using (var drawing = value.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, DrawingWidth, DrawingHeight));
        }

        return Success;
    }
}
