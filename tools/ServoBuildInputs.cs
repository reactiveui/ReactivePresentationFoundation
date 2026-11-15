// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Fingerprints the first-party sources selected by the Servo builder.</summary>
internal static class ServoBuildInputs
{
    /// <summary>Creates a sorted, repository-relative SHA-256 manifest using LF line endings.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="modules">The native modules installed by the extension.</param>
    /// <returns>The manifest text.</returns>
    internal static async Task<string> Capture(string root, IEnumerable<string> modules)
    {
        const string Builder = "tools/BuildServoEngine.cs";
        var paths = new SortedSet<string>(StringComparer.Ordinal) { Builder };
        foreach (var line in await File.ReadAllLinesAsync(Path.Combine(root, Builder)))
        {
            const string Include = "#:include ";
            if (line.StartsWith(Include, StringComparison.Ordinal))
            {
                var name = line[Include.Length..].Trim();
                ValidateName(name);
                _ = paths.Add($"tools/{name}");
            }
        }

        foreach (var module in modules)
        {
            ValidateName(module);
            _ = paths.Add($"native/rpf-servo/{module}");
        }

        var result = new System.Text.StringBuilder();
        foreach (var path in paths)
        {
            await using var stream = File.OpenRead(Path.Combine(root, path));
            var hash = await System.Security.Cryptography.SHA256.HashDataAsync(stream);
            _ = result.Append(Convert.ToHexString(hash)).Append("  ").Append(path).Append('\n');
        }

        return result.ToString();
    }

    /// <summary>Restricts selected input names to direct children of their source directories.</summary>
    /// <param name="name">The requested file name.</param>
    private static void ValidateName(string name)
    {
        if (!string.IsNullOrWhiteSpace(name) && name is not ("." or "..") && !name.Contains('/') && !name.Contains('\\'))
        {
            return;
        }

        throw new InvalidDataException($"Invalid Servo build input name: {name}");
    }
}
