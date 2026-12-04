// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Tells how the popup is shown and how the desktop is set up.</summary>
[Flags]
internal enum PopupPlacementOptions
{
    /// <summary>No option.</summary>
    None = 0,

    /// <summary>The popup is drawn in a transparent window.</summary>
    Transparent = 1,

    /// <summary>Menus drop right aligned.</summary>
    DropFromRight = Transparent << 1,

    /// <summary>A popup higher up the chain had to drop the other way.</summary>
    DropOpposite = DropFromRight << 1,
}
