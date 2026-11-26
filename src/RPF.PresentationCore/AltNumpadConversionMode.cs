// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
namespace System.Windows.Input;

/// <summary>Identifies how the number typed on the numeric keypad while Alt is held is converted to text.</summary>
internal enum AltNumpadConversionMode
{
    /// <summary>The number is a byte or double byte of the OEM code page.</summary>
    OEMCodePage,

    /// <summary>The number is a byte or double byte of the default (ANSI) code page, entered with a leading zero.</summary>
    DefaultCodePage,

    /// <summary>The number is hexadecimal and a byte or double byte of the default code page.</summary>
    HexDefaultCodePage,

    /// <summary>The number is hexadecimal and a UTF-16 code unit.</summary>
    HexUnicode,
}
