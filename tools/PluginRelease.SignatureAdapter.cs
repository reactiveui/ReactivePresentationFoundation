// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Invokes the managed SafeSign adapters for the native plugin signature formats.</summary>
    /// <param name="arguments">The operation and file paths; credentials are inherited through the environment.</param>
    /// <returns>The signature operation.</returns>
    private static Task SignatureAdapter(IEnumerable<string> arguments) => Run(
        "dotnet",
        Prepend(["run", "--project", Path.Combine(Root, "tools", "RPF.Signing", "RPF.Signing.csproj"), "--configuration", "Release", "--"], arguments),
        Root);
}
