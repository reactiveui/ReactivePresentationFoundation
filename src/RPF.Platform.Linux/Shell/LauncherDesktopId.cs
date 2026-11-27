// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Linux;

/// <summary>Finds the desktop file ID that identifies the application to the launcher.</summary>
internal static class LauncherDesktopId
{
    /// <summary>The name of the variable that names the desktop file explicitly. This is an RPF option.</summary>
    internal const string OptionVariable = "RPF_DESKTOP_FILE_ID";

    /// <summary>The name of the variable that the desktop sets to the desktop file that launched the application.</summary>
    internal const string LaunchedVariable = "GIO_LAUNCHED_DESKTOP_FILE";

    /// <summary>The extension of a desktop file.</summary>
    private const string Extension = ".desktop";

    /// <summary>Finds the desktop file ID: the RPF option, else the file the desktop launched the application from, else the name of the program.</summary>
    /// <remarks>The name of the program is also the application ID of the Wayland windows of the application.</remarks>
    /// <param name="read">Reads a variable of the environment.</param>
    /// <param name="processPath">The path of the running program.</param>
    /// <returns>The ID with the desktop file extension, or null when none can be found.</returns>
    internal static string? Resolve(Func<string, string?> read, string? processPath)
    {
        var explicitId = read(OptionVariable);
        if (!string.IsNullOrWhiteSpace(explicitId))
        {
            return WithExtension(explicitId.Trim());
        }

        var launched = read(LaunchedVariable);
        if (!string.IsNullOrWhiteSpace(launched))
        {
            return WithExtension(Path.GetFileName(launched.Trim()));
        }

        var name = Path.GetFileNameWithoutExtension(processPath);
        return string.IsNullOrEmpty(name) ? null : WithExtension(name);
    }

    /// <summary>Builds the application URI that the launcher interface identifies an entry by.</summary>
    /// <param name="desktopId">The desktop file ID.</param>
    /// <returns>The URI.</returns>
    internal static string ToApplicationUri(string desktopId) => $"application://{desktopId}";

    /// <summary>Adds the desktop file extension when it is missing.</summary>
    /// <param name="id">The ID.</param>
    /// <returns>The ID with the extension.</returns>
    private static string WithExtension(string id) => id.EndsWith(Extension, StringComparison.Ordinal) ? id : id + Extension;
}
