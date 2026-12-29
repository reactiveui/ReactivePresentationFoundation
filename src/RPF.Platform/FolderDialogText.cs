// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace RPF.Platform;

/// <summary>Retrieves shared folder-dialog text from the presentation assembly.</summary>
internal static class FolderDialogText
{
    /// <summary>Gets the warning in the current user-interface culture.</summary>
    /// <param name="presentationAssembly">The assembly containing the common-dialog resources.</param>
    /// <returns>The localized warning.</returns>
    internal static string Warning(Assembly presentationAssembly) => Get(presentationAssembly, "GtkFolderInvalidSelection");

    /// <summary>Gets the folder-name label in the current user-interface culture.</summary>
    /// <param name="presentationAssembly">The assembly containing the common-dialog resources.</param>
    /// <returns>The localized label.</returns>
    internal static string NameLabel(Assembly presentationAssembly) => Get(presentationAssembly, "CocoaFolderNameLabel");

    /// <summary>Gets the custom-places heading in the current user-interface culture.</summary>
    /// <param name="presentationAssembly">The assembly containing the common-dialog resources.</param>
    /// <returns>The localized heading.</returns>
    internal static string PlacesLabel(Assembly presentationAssembly) => Get(presentationAssembly, "CocoaFolderPlacesLabel");

    /// <summary>Gets one shared text resource.</summary>
    /// <param name="presentationAssembly">The assembly containing the common-dialog resources.</param>
    /// <param name="resourceName">The resource identifier.</param>
    /// <returns>The localized text.</returns>
    private static string Get(Assembly presentationAssembly, string resourceName) =>
        new ResourceManager("Microsoft.Win32.CommonDialogResources", presentationAssembly)
            .GetString(resourceName, CultureInfo.CurrentUICulture)!;
}
