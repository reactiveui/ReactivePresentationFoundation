// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentViewerConstants.cs.
namespace MS.Internal.Documents;

/// <summary>The limits of the zoom and of the number of pages across that the document viewer and its grid share.</summary>
internal static class DocumentViewerConstants
{
    /// <summary>The smallest zoom percentage of the viewer.</summary>
    internal const double MinimumZoom = 5.0;

    /// <summary>The smallest zoom percentage of the thumbnail view.</summary>
    internal const double MinimumThumbnailsZoom = 12.5;

    /// <summary>The largest zoom percentage of the viewer.</summary>
    internal const double MaximumZoom = 5000.0;

    /// <summary>The largest number of pages across.</summary>
    internal const int MaximumMaxPagesAcross = 32;

    /// <summary>The number of percentage points of a scale of one.</summary>
    internal const double PercentPerScale = 100.0;

    /// <summary>Gets the smallest scale, where one is the natural size of a page.</summary>
    internal static double MinimumScale => MinimumZoom / PercentPerScale;

    /// <summary>Gets the smallest scale of the thumbnail view.</summary>
    internal static double MinimumThumbnailsScale => MinimumThumbnailsZoom / PercentPerScale;

    /// <summary>Gets the largest scale.</summary>
    internal static double MaximumScale => MaximumZoom / PercentPerScale;
}
