// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>Defines the first-line indentation preference of a paragraph.</summary>
public partial class Paragraph
{
    /// <summary>Identifies the first-line indentation in device-independent pixels.</summary>
#nullable disable annotations
    public static readonly DependencyProperty TextIndentProperty = DependencyProperty.Register(
        nameof(TextIndent),
        typeof(double),
        typeof(Paragraph),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidTextIndent);
#nullable restore annotations

    /// <summary>Defines the absolute native indentation limit.</summary>
    private const double MaximumTextIndent = 1_000_000D;

    /// <summary>Gets or sets the first-line indentation in device-independent pixels.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double TextIndent { get => (double)GetValue(TextIndentProperty)!; set => SetValue(TextIndentProperty, value); }

    /// <summary>Checks the inclusive native indentation limits, excluding nonfinite values.</summary>
    /// <param name="value">The requested indentation.</param>
    /// <returns>Whether the indentation is within the native range.</returns>
    private static bool IsValidTextIndent(object value) => value is double indent && indent >= -MaximumTextIndent && indent <= MaximumTextIndent;
}
