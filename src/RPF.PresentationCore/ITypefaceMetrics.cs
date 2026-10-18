// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Media;

namespace MS.Internal.FontFace;

#nullable disable

/// <summary>Defines the canonical typeface metrics and adjusted-name contract.</summary>
internal interface ITypefaceMetrics
{
    /// <summary>Gets the lowercase x-height in em units.</summary>
    double XHeight { get; }

    /// <summary>Gets the capital-letter height in em units.</summary>
    double CapsHeight { get; }

    /// <summary>Gets the underline position relative to the baseline.</summary>
    double UnderlinePosition { get; }

    /// <summary>Gets the underline thickness in em units.</summary>
    double UnderlineThickness { get; }

    /// <summary>Gets the strikethrough position relative to the baseline.</summary>
    double StrikethroughPosition { get; }

    /// <summary>Gets the strikethrough thickness in em units.</summary>
    double StrikethroughThickness { get; }

    /// <summary>Gets whether the typeface uses symbol encoding.</summary>
    bool Symbol { get; }

    /// <summary>Gets the font-style simulation flags.</summary>
    StyleSimulations StyleSimulations { get; }

    /// <summary>Gets the localized face names adjusted by the font differentiator.</summary>
    IDictionary<XmlLanguage, string> AdjustedFaceNames { get; }
}
