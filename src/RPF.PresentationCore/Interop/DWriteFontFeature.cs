// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 DWriteFontFeature.h.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace MS.Internal.Text.TextInterface;

#nullable disable

/// <summary>Identifies a typographic feature and its execution parameter.</summary>
/// <param name="dwriteNameTag">The OpenType feature identifier.</param>
/// <param name="dwriteParameter">The feature enable value or selector index.</param>
/// <remarks>The field layout matches the native DWRITE_FONT_FEATURE representation.</remarks>
[StructLayout(LayoutKind.Sequential)]
[SuppressMessage("Performance", "PSH1005", Justification = "The canonical native feature struct declares no equality members.")]
internal struct DWriteFontFeature(DWriteFontFeatureTag dwriteNameTag, uint dwriteParameter)
{
    /// <summary>Identifies the OpenType feature.</summary>
    [SuppressMessage("Style", "SST1307", Justification = "Preserves the canonical native field name nameTag.")]
    [SuppressMessage("Design", "SST1401", Justification = "Preserves the canonical mutable public field and sequential native layout.")]
    public DWriteFontFeatureTag nameTag = dwriteNameTag;

    /// <summary>Specifies the feature enable value or selector index.</summary>
    [SuppressMessage("Style", "SST1307", Justification = "Preserves the canonical native field name parameter.")]
    [SuppressMessage("Design", "SST1401", Justification = "Preserves the canonical mutable public field and sequential native layout.")]
    public uint parameter = dwriteParameter;
}
