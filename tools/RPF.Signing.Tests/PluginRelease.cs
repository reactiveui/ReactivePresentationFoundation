// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Tests the release command workspace contract.</summary>
internal static partial class PluginRelease
{
    /// <summary>The build command.</summary>
    private const string BuildOperation = "build";

    /// <summary>Checks release arguments.</summary>
    /// <param name="arguments">Command arguments.</param>
    internal static void Check(string[] arguments) => ValidateArguments(arguments);
}
