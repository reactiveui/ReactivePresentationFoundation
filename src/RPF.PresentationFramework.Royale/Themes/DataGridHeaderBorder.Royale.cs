// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
namespace Microsoft.Windows.Themes;

/// <content>Gives the data grid header the colors of the Royale theme.</content>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>Gets the colors of the theme, which are those of the silver color scheme of Luna.</summary>
    private static HeaderPalette Palette => Silver;
}
