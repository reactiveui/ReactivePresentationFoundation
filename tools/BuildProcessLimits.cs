// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Bounds compiler concurrency in repository build and verification commands.</summary>
internal static class BuildProcessLimits
{
    /// <summary>The maximum simultaneous build processors.</summary>
    private const string MaximumProcessors = "2";

    /// <summary>The maximum simultaneous processors for multi-target package builds.</summary>
    private const string MaximumPackProcessors = "1";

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
        var maximumProcessors = GetMaximumProcessors(command);
        if (usesMsBuild || command is "test" or "run")
        {
            _ = info.Environment.TryAdd("DOTNET_PROCESSOR_COUNT", maximumProcessors);
        }

        if (!usesMsBuild)
        {
            return;
        }

        info.ArgumentList.Add($"-maxcpucount:{maximumProcessors}");
        info.ArgumentList.Add("-property:BuildInParallel=false");
    }

    /// <summary>Selects the processor cap for a .NET command.</summary>
    /// <param name="command">The .NET subcommand.</param>
    /// <returns>The processor cap.</returns>
    private static string GetMaximumProcessors(string command) => command == "pack" ? MaximumPackProcessors : MaximumProcessors;
}
