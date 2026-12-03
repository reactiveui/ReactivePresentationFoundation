// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf 10.0.13; retained source and license:
// validation/COHORTS.md (cohort XamlSourceInfoParityV3899); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Diagnostics;

namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Represents information about an object's XAML source document.</summary>
[DebuggerDisplay("{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}")]
public class XamlSourceInfo
{
    /// <summary>Gets the URI of the source document where the element is declared.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public Uri SourceUri { get; private set; }

    /// <summary>Gets the line number in the source document where the element is declared.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public int LineNumber { get; private set; }

    /// <summary>Gets the position on the line in the source document where the element is declared.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public int LinePosition { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="XamlSourceInfo"/> class.</summary>
    /// <param name="sourceUri">The URI of the source document where the element is declared.</param>
    /// <param name="lineNumber">The line number in the source document where the element is declared.</param>
    /// <param name="linePosition">The position on the line in the source document where the element is declared.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1201", Justification = "The member order follows the canonical WPF declaration.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit constructor preserves canonical public construction and assignment order.")]
    public XamlSourceInfo(Uri sourceUri, int lineNumber, int linePosition)
    {
        SourceUri = sourceUri;
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }
}

#nullable restore annotations
