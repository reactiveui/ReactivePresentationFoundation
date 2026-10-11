// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/MS/Internal/Printing/Configuration/DevModeFields.cs.
namespace System.Printing.Interop;

/// <summary>The flags of a DEVMODE that say which of its fields are set.</summary>
[Flags]
internal enum DevModeFields : uint
{
    /// <summary>No field is set.</summary>
    None = 0,

    /// <summary>The orientation.</summary>
    Orientation = 0x0000_0001,

    /// <summary>The paper size code.</summary>
    PaperSize = 0x0000_0002,

    /// <summary>The paper length.</summary>
    PaperLength = 0x0000_0004,

    /// <summary>The paper width.</summary>
    PaperWidth = 0x0000_0008,

    /// <summary>The scale.</summary>
    Scale = 0x0000_0010,

    /// <summary>The number of copies.</summary>
    Copies = 0x0000_0100,

    /// <summary>The paper source.</summary>
    DefaultSource = 0x0000_0200,

    /// <summary>The print quality.</summary>
    PrintQuality = 0x0000_0400,

    /// <summary>The color mode.</summary>
    Color = 0x0000_0800,

    /// <summary>The duplex mode.</summary>
    Duplex = 0x0000_1000,

    /// <summary>The vertical resolution.</summary>
    YResolution = 0x0000_2000,

    /// <summary>The TrueType option.</summary>
    TrueTypeOption = 0x0000_4000,

    /// <summary>The collation.</summary>
    Collate = 0x0000_8000,

    /// <summary>The media type.</summary>
    MediaType = 0x0200_0000,
}
