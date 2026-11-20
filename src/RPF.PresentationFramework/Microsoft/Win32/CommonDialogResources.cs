// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;

namespace Microsoft.Win32;

/// <summary>Supplies common-dialog diagnostics and supplemental GTK labels.</summary>
internal static class CommonDialogResources
{
    /// <summary>The resource manager for common-dialog strings.</summary>
    private static readonly ResourceManager Resources = new(typeof(CommonDialogResources));

    /// <summary>Gets a string for the caller's user-interface culture.</summary>
    /// <param name="key">The resource identifier.</param>
    /// <returns>The localized string.</returns>
    internal static string GetString(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture)!;
}
