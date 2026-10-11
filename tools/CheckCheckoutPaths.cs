// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property TargetFramework=net10.0

using System.Diagnostics;
using System.Text.Json;

namespace RPF.Tools;

/// <summary>Checks Git paths for collisions on case-insensitive checkout hosts.</summary>
/// <remarks>
/// Run from the repository with no arguments to inspect the index, or --tree COMMIT to
/// inspect a frozen commit. Worktree modifications and untracked files are not inspected.
/// This checks case collisions, including directory components, rather than all Windows
/// filename restrictions. It does not change the index, configuration, or worktree.
/// </remarks>
internal static class CheckCheckoutPaths
{
    /// <summary>Bounds the read-only Git inventory operation.</summary>
    private static readonly TimeSpan GitDeadline = TimeSpan.FromSeconds(30);

    /// <summary>Reads the requested Git paths and reports case-insensitive collisions.</summary>
    /// <param name="args">No arguments for the index, or --tree followed by a tree-ish.</param>
    /// <returns>Zero for a collision-free inventory; one for collisions or an inventory failure.</returns>
    internal static async Task<int> Main(string[] args)
    {
        try
        {
            var paths = await ReadPaths(args).ConfigureAwait(false);
            var prefixes = new Dictionary<string, (string Path, bool Directory)>(StringComparer.OrdinalIgnoreCase);
            var failures = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                CheckPath(path, prefixes, failures);
            }

            foreach (var failure in failures)
            {
                await Console.Error.WriteLineAsync(failure).ConfigureAwait(false);
            }

            if (failures.Count != 0)
            {
                return 1;
            }

            await Console.Out.WriteLineAsync($"Case-insensitive checkout paths: {paths.Length} tracked paths checked; no collisions.").ConfigureAwait(false);
            return 0;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            await Console.Error.WriteLineAsync(error.Message).ConfigureAwait(false);
            return 1;
        }
    }

    /// <summary>Checks each file and directory prefix without depending on the host filesystem.</summary>
    /// <param name="path">The Git path with slash separators.</param>
    /// <param name="prefixes">The first spelling and kind of each path prefix.</param>
    /// <param name="failures">The distinct diagnostic messages.</param>
    private static void CheckPath(string path, Dictionary<string, (string Path, bool Directory)> prefixes, SortedSet<string> failures)
    {
        var offset = 0;
        while (true)
        {
            var slash = path.IndexOf('/', offset);
            var directory = slash >= 0;
            var prefix = directory ? path[..slash] : path;
            if (prefixes.TryGetValue(prefix, out var existing))
            {
                if (!string.Equals(existing.Path, prefix, StringComparison.Ordinal))
                {
                    _ = failures.Add($"Case-insensitive path collision: \"{JsonEncodedText.Encode(existing.Path)}\" and \"{JsonEncodedText.Encode(prefix)}\".");
                }

                if (existing.Directory != directory)
                {
                    _ = failures.Add($"File/directory path collision: \"{JsonEncodedText.Encode(existing.Path)}\" and \"{JsonEncodedText.Encode(prefix)}\".");
                }
            }
            else
            {
                prefixes.Add(prefix, (prefix, directory));
            }

            if (!directory)
            {
                return;
            }

            offset = slash + 1;
        }
    }

    /// <summary>Reads NUL-delimited paths so spaces, newlines, and non-ASCII names remain intact.</summary>
    /// <param name="args">The inventory selection arguments.</param>
    /// <returns>The distinct Git paths.</returns>
    private static async Task<string[]> ReadPaths(string[] args)
    {
        var info = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        if (args.Length == 0)
        {
            info.ArgumentList.Add("ls-files");
            info.ArgumentList.Add("--cached");
            info.ArgumentList.Add("-z");
        }
        else if (args.Length == 2 && args[0] == "--tree" && args[1].Length != 0 && args[1][0] != '-')
        {
            info.ArgumentList.Add("ls-tree");
            info.ArgumentList.Add("-r");
            info.ArgumentList.Add("--name-only");
            info.ArgumentList.Add("-z");
            info.ArgumentList.Add(args[1]);
            info.ArgumentList.Add("--");
        }
        else
        {
            throw new ArgumentException("Usage: dotnet run --file tools/CheckCheckoutPaths.cs -- [--tree TREE]");
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException("Could not start Git.");
        using var deadline = new CancellationTokenSource(GitDeadline);
        var output = process.StandardOutput.ReadToEndAsync(deadline.Token);
        var errors = process.StandardError.ReadToEndAsync(deadline.Token);
        try
        {
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            var standardOutput = await output.ConfigureAwait(false);
            var standardError = await errors.ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"Git inventory failed ({process.ExitCode}): {standardError}");
            }

            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in standardOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                _ = paths.Add(path);
            }

            var result = new string[paths.Count];
            paths.CopyTo(result);
            return result;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
