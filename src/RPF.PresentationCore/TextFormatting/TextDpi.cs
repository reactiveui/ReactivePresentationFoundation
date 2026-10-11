// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Provides the current process-wide default text DPI scale.</summary>
internal static class TextDpi
{
    /// <summary>The AppContext key shared with the Rust WPF platform bootstrap.</summary>
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>The compatibility scale used before a platform supplies a valid system scale.</summary>
    private const double DefaultScale = 1;

    /// <summary>Gets the most recently published finite positive process scale.</summary>
    /// <remarks>The value is read for each new text object so a late bootstrap affects future instances.</remarks>
    internal static double DefaultPixelsPerDip
    {
        get
        {
            return AppContext.GetData(SystemPixelsPerDipKey) is double scale && double.IsFinite(scale) && scale > 0 ? scale : DefaultScale;
        }
    }
}
