// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace ReactivePresentationFoundation.Tools;

/// <summary>Creates a signed commit on the repository's main branch.</summary>
internal static class GitHubCommit
{
    /// <summary>The GitHub repository receiving the commit.</summary>
    private const string Repository = "ChrisPulman/ReactivePresentationFoundation";

    /// <summary>Recognized UTF-8 text file extensions whose line endings are normalized for GitHub.</summary>
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".c", ".cc", ".cpp", ".cs", ".css", ".cshtml", ".csproj", ".editorconfig", ".fs", ".fsproj",
        ".gitattributes", ".gitignore", ".h", ".hpp", ".htm", ".html", ".js", ".json", ".jsx", ".md",
        ".props", ".ps1", ".py", ".razor", ".resx", ".rst", ".rtf", ".sh", ".sln", ".slnx", ".targets", ".toml",
        ".svg", ".ts", ".tsx", ".txt", ".vb", ".vbproj", ".xml", ".xaml", ".yml", ".yaml", ".template", ".before", ".lock",
    };

    /// <summary>Decodes recognized text files without replacing invalid UTF-8 sequences.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Validates local state and creates a signed commit on GitHub.</summary>
    /// <param name="args">The Conventional Commits subject.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task Main(string[] args)
    {
        ValidateArguments(args);
        var head = await GetMatchingHeadAsync();
        var paths = await GetChangedPathsAsync();
        var fileChanges = await CreateFileChangesAsync(paths);
        var payload = CreatePayload(head, args[0], fileChanges.Additions, fileChanges.Deletions);
        var commit = await CreateCommitAsync(payload);
        await SynchronizeLocalRepositoryAsync(head, commit, paths.Length);
    }

    /// <summary>Checks that the caller supplied one commit subject.</summary>
    /// <param name="args">The command-line arguments.</param>
    private static void ValidateArguments(string[] args)
    {
        if (args.Length == 1)
        {
            return;
        }

        throw new ArgumentException("Supply a Conventional Commits subject.");
    }

    /// <summary>Verifies that local HEAD matches GitHub's main branch.</summary>
    /// <returns>The matching commit object ID.</returns>
    private static async Task<string> GetMatchingHeadAsync()
    {
        var head = (await Run("git", ["rev-parse", "HEAD"])).Trim();
        var remote = (await Run("gh", ["api", $"repos/{Repository}/branches/main", "--jq", ".commit.sha"])).Trim();
        if (head != remote)
        {
            throw new InvalidOperationException("Local HEAD differs from GitHub main. Reconcile changes before committing.");
        }

        return head;
    }

    /// <summary>Collects the tracked and untracked repository changes.</summary>
    /// <returns>Distinct changed paths.</returns>
    private static async Task<string[]> GetChangedPathsAsync()
    {
        var tracked = await Run("git", ["diff", "HEAD", "--name-only", "-z"]);
        var untracked = await Run("git", ["ls-files", "--others", "--exclude-standard", "-z"]);
        var paths = new HashSet<string>(StringComparer.Ordinal);
        AddPaths(paths, tracked);
        AddPaths(paths, untracked);
        if (paths.Count == 0)
        {
            throw new InvalidOperationException("There are no changes to commit.");
        }

        return [.. paths];
    }

    /// <summary>Adds null-delimited Git paths to a set.</summary>
    /// <param name="paths">The destination set.</param>
    /// <param name="output">Git's null-delimited path output.</param>
    private static void AddPaths(HashSet<string> paths, string output)
    {
        foreach (var path in output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            _ = paths.Add(path);
        }
    }

    /// <summary>Builds GraphQL additions and deletions from the changed files.</summary>
    /// <param name="paths">The changed repository paths.</param>
    /// <returns>The additions and deletions for GitHub's commit API.</returns>
    private static async Task<(JsonArray Additions, JsonArray Deletions)> CreateFileChangesAsync(string[] paths)
    {
        var additions = new JsonArray();
        var deletions = new JsonArray();
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                var bytes = await File.ReadAllBytesAsync(path);
                bytes = NormalizeTextLineEndings(path, bytes);
                additions.Add((JsonNode)new JsonObject { ["path"] = path, ["contents"] = Convert.ToBase64String(bytes) });
            }
            else
            {
                deletions.Add((JsonNode)new JsonObject { ["path"] = path });
            }
        }

        return (additions, deletions);
    }

    /// <summary>Normalizes CRLF only for recognized UTF-8 text files.</summary>
    /// <param name="path">The repository-relative file path.</param>
    /// <param name="bytes">The original file contents.</param>
    /// <returns>Normalized text bytes, or the original bytes for binary or unrecognized files.</returns>
    private static byte[] NormalizeTextLineEndings(string path, byte[] bytes)
    {
        if (!TextExtensions.Contains(Path.GetExtension(path)) && Path.GetFileName(path) is not ("LICENSE" or "LICENCE"))
        {
            return bytes;
        }

        string content;
        try
        {
            content = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return bytes;
        }

        return content.Contains("\r\n", StringComparison.Ordinal)
            ? StrictUtf8.GetBytes(content.Replace("\r\n", "\n", StringComparison.Ordinal))
            : bytes;
    }

    /// <summary>Creates the GitHub GraphQL commit request.</summary>
    /// <param name="head">The expected branch head.</param>
    /// <param name="subject">The commit headline.</param>
    /// <param name="additions">Files and contents to add.</param>
    /// <param name="deletions">Paths to delete.</param>
    /// <returns>The GraphQL request payload.</returns>
    private static JsonObject CreatePayload(string head, string subject, JsonArray additions, JsonArray deletions)
    {
        return new JsonObject
        {
            ["query"] = "mutation($input:CreateCommitOnBranchInput!){createCommitOnBranch(input:$input){commit{oid url signature{isValid state}}}}",
            ["variables"] = new JsonObject
            {
                ["input"] = new JsonObject
                {
                    ["branch"] = new JsonObject { ["repositoryNameWithOwner"] = Repository, ["branchName"] = "main" },
                    ["expectedHeadOid"] = head,
                    ["message"] = new JsonObject { ["headline"] = subject, ["body"] = "- Keep independently authored portable runtime and SDK integration verifiable.\n\n[skip ci]" },
                    ["fileChanges"] = new JsonObject { [nameof(additions)] = additions, [nameof(deletions)] = deletions },
                },
            },
        };
    }

    /// <summary>Creates the remote commit and verifies its signature.</summary>
    /// <param name="payload">The GraphQL request payload.</param>
    /// <returns>The verified commit response node.</returns>
    private static async Task<JsonNode> CreateCommitAsync(JsonObject payload)
    {
        var response = await Run("gh", ["api", "graphql", "--input", "-"], payload.ToJsonString());
        var result = JsonNode.Parse(response) ?? throw new InvalidOperationException("GitHub returned no result.");
        if (result["errors"] is not null)
        {
            throw new InvalidOperationException(result["errors"]!.ToJsonString());
        }

        var commit = result["data"]?["createCommitOnBranch"]?["commit"]
            ?? throw new InvalidOperationException("GitHub did not return a commit.");
        if (commit["signature"]?["isValid"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException("GitHub commit signature was not valid.");
        }

        return commit;
    }

    /// <summary>Fetches the commit and synchronizes the local index safely.</summary>
    /// <param name="expectedHead">The local HEAD recorded before the remote commit.</param>
    /// <param name="commit">The verified remote commit.</param>
    /// <param name="changedFileCount">The number of paths included in the commit.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SynchronizeLocalRepositoryAsync(string expectedHead, JsonNode commit, int changedFileCount)
    {
        var oid = commit["oid"]!.GetValue<string>();
        await Console.Out.WriteLineAsync($"Signed commit: {commit["url"]} ({changedFileCount} files)");
        await Run("git", ["fetch", "origin", "main"]);
        var currentHead = (await Run("git", ["rev-parse", "HEAD"])).Trim();
        if (currentHead != expectedHead)
        {
            throw new InvalidOperationException("Local HEAD changed during the operation; inspect before synchronizing.");
        }

        await Run("git", ["reset", "--mixed", oid]);
    }

    /// <summary>Runs a process and returns its standard output.</summary>
    /// <param name="executable">The executable to start.</param>
    /// <param name="arguments">Arguments passed to the executable.</param>
    /// <param name="input">Optional text written to standard input.</param>
    /// <returns>The process's standard output.</returns>
    private static async Task<string> Run(string executable, string[] arguments, string? input = null)
    {
        var start = new ProcessStartInfo(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = input is not null,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Cannot start {executable}.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null)
        {
            await process.StandardInput.WriteAsync(input);
            process.StandardInput.Close();
        }

#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        if (status.Canceled || status.Signal is not null)
        {
            throw new InvalidOperationException($"{executable} did not exit normally: {status.Signal}.");
        }

        var exitCode = status.ExitCode;
#else
        await process.WaitForExitAsync();
        var exitCode = process.ExitCode;
#endif
        if (exitCode != 0)
        {
            throw new InvalidOperationException(await error);
        }

        return await output;
    }
}
