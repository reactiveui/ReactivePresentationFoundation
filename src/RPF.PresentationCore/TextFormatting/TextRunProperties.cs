// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextRunProperties.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Describes character properties that can vary between text runs.</summary>
public abstract class TextRunProperties
{
    /// <summary>Stores the caller's device pixel scale.</summary>
    private double _pixelsPerDip = TextDpi.DefaultPixelsPerDip;

    /// <summary>Gets the typeface used to format the run.</summary>
    public abstract Typeface Typeface { get; }

    /// <summary>Gets the font size used to format and display text.</summary>
    public abstract double FontRenderingEmSize { get; }

    /// <summary>Gets the font size used to determine subtle changes in font hinting.</summary>
    public abstract double FontHintingEmSize { get; }

    /// <summary>Gets the text decorations applied to the run.</summary>
    public abstract TextDecorationCollection TextDecorations { get; }

    /// <summary>Gets the brush used to fill the text.</summary>
    public abstract Brush ForegroundBrush { get; }

    /// <summary>Gets the brush used to paint the background of the run.</summary>
    public abstract Brush BackgroundBrush { get; }

    /// <summary>Gets the culture information for the run.</summary>
    public abstract CultureInfo CultureInfo { get; }

    /// <summary>Gets the text effects applied to the run.</summary>
    public abstract TextEffectCollection TextEffects { get; }

    /// <summary>Gets the vertical alignment of the run's text box.</summary>
    public virtual BaselineAlignment BaselineAlignment => BaselineAlignment.Baseline;

    /// <summary>Gets the typography properties for the run.</summary>
    public virtual TextRunTypographyProperties TypographyProperties => null;

    /// <summary>Gets the number substitution options for the run.</summary>
    public virtual NumberSubstitution NumberSubstitution => null;

    /// <summary>Gets or sets the number of physical pixels per device-independent pixel.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF's explicit accessor metadata without compiler-generated accessor attributes.")]
    public double PixelsPerDip
    {
        get => _pixelsPerDip;
        set => _pixelsPerDip = value;
    }
}
