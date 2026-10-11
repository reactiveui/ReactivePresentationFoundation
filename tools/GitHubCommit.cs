using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace ReactivePresentationFoundation.Tools;

internal sealed class GitHubCommit
{
    private const string Repository = "ChrisPulman/ReactivePresentationFoundation";

    private static async Task Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Supply a Conventional Commits subject.");

        var head = (await Run("git", ["rev-parse", "HEAD"])).Trim();
        var remote = (await Run("gh", ["api", $"repos/{Repository}/branches/main", "--jq", ".commit.sha"])).Trim();
        if (head != remote) throw new InvalidOperationException("Local HEAD differs from GitHub main. Reconcile changes before committing.");

        var paths = (await Run("git", ["diff", "HEAD", "--name-only", "-z"]))
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Concat((await Run("git", ["ls-files", "--others", "--exclude-standard", "-z"]))
                .Split('\0', StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var additions = new JsonArray();
        var deletions = new JsonArray();
        foreach (var path in paths)
        {
            if (!File.Exists(path))
            {
                deletions.Add((JsonNode)new JsonObject { ["path"] = path });
                continue;
            }

            var content = await File.ReadAllTextAsync(path);
            var bytes = Encoding.UTF8.GetBytes(content.Replace("\r\n", "\n", StringComparison.Ordinal));
            additions.Add((JsonNode)new JsonObject { ["path"] = path, ["contents"] = Convert.ToBase64String(bytes) });
        }

        if (paths.Length == 0) throw new InvalidOperationException("There are no changes to commit.");

        var payload = new JsonObject
        {
            ["query"] = "mutation($input:CreateCommitOnBranchInput!){createCommitOnBranch(input:$input){commit{oid url signature{isValid state}}}}",
            ["variables"] = new JsonObject
            {
                ["input"] = new JsonObject
                {
                    ["branch"] = new JsonObject { ["repositoryNameWithOwner"] = Repository, ["branchName"] = "main" },
                    ["expectedHeadOid"] = head,
                    ["message"] = new JsonObject { ["headline"] = args[0], ["body"] = "- Keep independently authored portable runtime and SDK integration verifiable.\n\n[skip ci]" },
                    ["fileChanges"] = new JsonObject { ["additions"] = additions, ["deletions"] = deletions },
                },
            },
        };
        var result = JsonNode.Parse(await Run("gh", ["api", "graphql", "--input", "-"], payload.ToJsonString()))
            ?? throw new InvalidOperationException("GitHub returned no result.");
        if (result["errors"] is not null) throw new InvalidOperationException(result["errors"]!.ToJsonString());
        var commit = result["data"]?["createCommitOnBranch"]?["commit"] ?? throw new InvalidOperationException("GitHub did not return a commit.");
        if (commit["signature"]?["isValid"]?.GetValue<bool>() != true) throw new InvalidOperationException("GitHub commit signature was not valid.");

        var oid = commit["oid"]!.GetValue<string>();
        Console.WriteLine($"Signed commit: {commit["url"]} ({paths.Length} files)");
        await Run("git", ["fetch", "origin", "main"]);
        if ((await Run("git", ["rev-parse", "HEAD"])).Trim() != head) throw new InvalidOperationException("Local HEAD changed during the operation; inspect before synchronizing.");
        await Run("git", ["reset", "--mixed", oid]);
    }

    private static async Task<string> Run(string executable, string[] arguments, string? input = null)
    {
        var start = new ProcessStartInfo(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = input is not null,
            UseShellExecute = false,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Cannot start {executable}.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null)
        {
            await process.StandardInput.WriteAsync(input);
            process.StandardInput.Close();
        }

        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException(await error);

        return await output;
    }
}
