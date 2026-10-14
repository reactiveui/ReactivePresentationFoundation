// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Bounds compiler concurrency in repository build and verification commands.</summary>
internal static class BuildProcessLimits
{
    /// <summary>The maximum simultaneous build processors.</summary>
    private const string MaximumProcessors = "2";

    /// <summary>Applies limits to .NET build commands without changing direct application execution.</summary>
    /// <param name="info">The owned process configuration.</param>
    /// <param name="isDotNet">Whether the command uses the .NET CLI.</param>
    internal static void Configure(System.Diagnostics.ProcessStartInfo info, bool isDotNet)
    {
        if (!isDotNet || info.ArgumentList.Count == 0)
        {
            return;
        }

        var command = info.ArgumentList[0];
        var usesMsBuild = command is "build" or "publish" or "pack" or "msbuild";
        if (usesMsBuild || command is "test" or "run")
        {
            _ = info.Environment.TryAdd("DOTNET_PROCESSOR_COUNT", MaximumProcessors);
        }

        if (!usesMsBuild)
        {
            return;
        }

        info.ArgumentList.Add($"-maxcpucount:{MaximumProcessors}");
        info.ArgumentList.Add("-property:BuildInParallel=false");
    }
}
