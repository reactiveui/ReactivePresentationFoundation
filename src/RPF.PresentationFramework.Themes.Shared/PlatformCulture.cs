// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/Shared/Microsoft/Windows/Themes/PlatformCulture.cs.
using System.Globalization;
using System.Windows;

namespace Microsoft.Windows.Themes;

/// <summary>Reports the reading direction of the culture the theme resources are presented in.</summary>
public static class PlatformCulture
{
    /// <summary>Gets the flow direction of the user interface culture.</summary>
    public static FlowDirection FlowDirection =>
        CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
}
