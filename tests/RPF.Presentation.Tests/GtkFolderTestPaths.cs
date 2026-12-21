// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Creates fixtures whose expected paths are independent of temporary-directory aliases.</summary>
internal static class GtkFolderTestPaths
{
    /// <summary>Creates a temporary directory with physical ancestor spelling.</summary>
    /// <param name="prefix">The fixture name prefix.</param>
    /// <returns>The existing temporary directory.</returns>
    internal static DirectoryInfo CreateTempSubdirectory(string prefix)
    {
        var directory = Directory.CreateTempSubdirectory(prefix);
        return OperatingSystem.IsWindows() ? directory : new DirectoryInfo(ResolvePhysicalDirectory(directory));
    }

    /// <summary>Resolves ancestor links using the filesystem independently of the production resolver.</summary>
    /// <param name="directory">The existing directory.</param>
    /// <returns>The physical directory path.</returns>
    private static string ResolvePhysicalDirectory(DirectoryInfo directory)
    {
        if (directory.ResolveLinkTarget(returnFinalTarget: true) is { } target)
        {
            return target.FullName;
        }

        return directory.Parent is { } parent
            ? Path.Combine(ResolvePhysicalDirectory(parent), directory.Name)
            : directory.FullName;
    }
}
