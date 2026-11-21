// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace RPF.Platform;

/// <summary>Retrieves the shared folder-validation warning from the presentation assembly.</summary>
internal static class FolderDialogAlertText
{
    /// <summary>Gets the warning in the current user-interface culture.</summary>
    /// <param name="presentationAssembly">The assembly containing the common-dialog resources.</param>
    /// <returns>The localized warning.</returns>
    internal static string Get(Assembly presentationAssembly) =>
        new ResourceManager("Microsoft.Win32.CommonDialogResources", presentationAssembly)
            .GetString("GtkFolderInvalidSelection", CultureInfo.CurrentUICulture)!;
}
