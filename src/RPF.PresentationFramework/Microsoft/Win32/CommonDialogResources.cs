// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;

namespace Microsoft.Win32;

/// <summary>Supplies WPF's localized common-dialog diagnostics.</summary>
internal static class CommonDialogResources
{
    /// <summary>The resource manager for the retained WPF messages.</summary>
    private static readonly ResourceManager Resources = new(typeof(CommonDialogResources));

    /// <summary>Gets a diagnostic for the caller's user-interface culture.</summary>
    /// <param name="key">The WPF resource identifier.</param>
    /// <returns>The localized diagnostic.</returns>
    internal static string GetString(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture)!;
}
