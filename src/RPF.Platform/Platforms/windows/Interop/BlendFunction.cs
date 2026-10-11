// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Describes how a layered window is blended with the screen (BLENDFUNCTION).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct BlendFunction
{
    /// <summary>Gets or sets the blend operation, which is AC_SRC_OVER.</summary>
    internal byte Operation { get; set; }

    /// <summary>Gets or sets the blend flags, which must be zero.</summary>
    internal byte Flags { get; set; }

    /// <summary>Gets or sets the constant alpha applied to the whole window.</summary>
    internal byte SourceAlpha { get; set; }

    /// <summary>Gets or sets the alpha format, which is AC_SRC_ALPHA for pixels with premultiplied alpha.</summary>
    internal byte AlphaFormat { get; set; }
}
