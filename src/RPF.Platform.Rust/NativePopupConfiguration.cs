// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust;

/// <summary>Defines the fixed-width version-one native screen geometry packet.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePopupConfiguration
{
    /// <summary>Gets or sets the Version packet value.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the Activate packet value.</summary>
    internal uint Activate { get; set; }

    /// <summary>Gets or sets the X packet value.</summary>
    internal double X { get; set; }

    /// <summary>Gets or sets the Y packet value.</summary>
    internal double Y { get; set; }

    /// <summary>Gets or sets the Width packet value.</summary>
    internal double Width { get; set; }

    /// <summary>Gets or sets the Height packet value.</summary>
    internal double Height { get; set; }

    /// <summary>Gets or sets the Reserved packet value.</summary>
    internal ulong Reserved { get; set; }
}
