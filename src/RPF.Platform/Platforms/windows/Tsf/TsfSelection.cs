// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>Mirrors <c>TS_SELECTION_ACP</c>: a selection and the end that holds the caret.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TsfSelection
{
    /// <summary>Gets or sets the start of the selection.</summary>
    internal int Start { get; set; }

    /// <summary>Gets or sets the end of the selection.</summary>
    internal int End { get; set; }

    /// <summary>Gets or sets the <c>TS_AE_*</c> end that holds the caret.</summary>
    internal int ActiveEnd { get; set; }

    /// <summary>Gets or sets a <c>BOOL</c>: whether the last character is an interim character.</summary>
    internal int InterimCharacter { get; set; }
}
