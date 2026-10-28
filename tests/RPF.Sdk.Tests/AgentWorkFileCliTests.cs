// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.Sdk.Tests;

/// <summary>Exercises the real file-based command with reflection-disabled JSON serialization.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>The actual file-based CLI must round-trip checkpoint proposals and confirmation without reflection.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FileCliPreparesAndConfirmsCheckpointWithReflectionDisabled()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var cli = await CreateFileCli(fixture.First, fixture.Root);
            var claim = await PublishFileCliTransition(cli, ClaimCommand, FirstOwner, RemoteFirstId);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var checkpoint = await PublishFileCliTransition(
                cli,
                RemoteCheckpoint,
                FirstOwner,
                RemoteFirstId,
                token,
                implementation,
                "file CLI checkpoint",
                RemoteTestEvidence,
                RemoteNextAction);
            await Assert.That(checkpoint[OwnershipGrantedKey]!.GetValue<bool>()).IsTrue();
            var visible = RemoteWork(fixture.Second).Execute(RemoteListCommand);
            var receipt = visible[ItemsKey]![0]![HistoricalCheckpointKey]!;
            await Assert.That(receipt[RemoteCommitKey]!.GetValue<string>()).IsEqualTo(implementation);
            await Assert.That(receipt["nextActions"]!.GetValue<string>()).IsEqualTo(RemoteNextAction);
            await Assert.That(Git(fixture.First, RemoteRevision, RemoteHead)).IsEqualTo(implementation);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Builds the real copied entry point once with an isolated dependency cache.</summary>
    /// <param name="root">The independent remote clone.</param>
    /// <param name="fixture">The fixture container.</param>
    /// <returns>The built reflection-disabled command.</returns>
    private static async Task<FileBasedRemoteCli> CreateFileCli(string root, string fixture)
    {
        var sourceRoot = FindRoot();
        var directory = Path.Combine(fixture, "file-cli");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, CliFile);
        var source = await File.ReadAllTextAsync(Path.Combine(sourceRoot, ToolsDirectory, CliFile));
        var project = Path.Combine(sourceRoot, ToolsDirectory, "RPF.BuildTools", "RPF.BuildTools.csproj").Replace('\\', '/');
        source = source.Replace("RPF.BuildTools/RPF.BuildTools.csproj", project, StringComparison.Ordinal).Replace(
            "using RPF.BuildTools;",
            """
            #:property JsonSerializerIsReflectionEnabledByDefault=false
            using RPF.BuildTools;
            if (System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault)
            {
                throw new InvalidOperationException("File CLI regression requires reflection-disabled serialization.");
            }
            """,
            StringComparison.Ordinal);
        await File.WriteAllTextAsync(path, source);
        var cli = new FileBasedRemoteCli(sourceRoot, root, path, Path.Combine(fixture, "file-cli-artifacts"));
        var warm = await cli.RunAsync(freshBuild: true, RemoteListCommand);
        await Assert.That(warm.Code).IsEqualTo(0).Because(warm.Error);
        return cli;
    }

    /// <summary>Runs actual prepare/confirm commands around a separately signed fixture publication.</summary>
    /// <param name="cli">The real command fixture.</param>
    /// <param name="arguments">The transition and its original arguments.</param>
    /// <returns>The actual confirmed JSON receipt.</returns>
    private static async Task<JsonObject> PublishFileCliTransition(FileBasedRemoteCli cli, params string[] arguments)
    {
        var remote = Git(cli.Root, RemoteCommand, "get-url", RemoteName);
        var before = Git(remote, RemoteRevision, RemoteHead);
        var prepared = await cli.RunAsync(freshBuild: false, [PrepareCommand, .. arguments]);
        await Assert.That(prepared.Code).IsEqualTo(0).Because(prepared.Error);
        var proposal = JsonNode.Parse(prepared.Output)!.AsObject();
        await Assert.That(proposal[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
        await Assert.That(Git(remote, RemoteRevision, RemoteHead)).IsEqualTo(before);
        var publication = PublishProposal(cli.Root, proposal);
        var confirmed = await cli.RunAsync(
            freshBuild: false,
            ConfirmCommand,
            proposal[OperationIdKey]!.GetValue<string>(),
            publication);
        await Assert.That(confirmed.Code).IsEqualTo(0).Because(confirmed.Error);
        await Assert.That(Git(remote, RemoteRevision, RemoteHead)).IsEqualTo(publication);
        return JsonNode.Parse(confirmed.Output)!.AsObject();
    }

    /// <summary>Runs the real file-based application against a remote clone with isolated build outputs.</summary>
    /// <param name="sourceRoot">The repository supplying the production source.</param>
    /// <param name="root">The isolated remote clone.</param>
    /// <param name="path">The copied production entry point.</param>
    /// <param name="artifacts">The private build output directory.</param>
    private sealed class FileBasedRemoteCli(string sourceRoot, string root, string path, string artifacts)
    {
        /// <summary>Gets the isolated command working tree.</summary>
        internal string Root => root;

        /// <summary>Executes the actual application, compiling once before reusing its isolated cache.</summary>
        /// <param name="freshBuild">Whether to freshly build the command and dependency.</param>
        /// <param name="arguments">The actual command arguments.</param>
        /// <returns>The normal exit code and captured command streams.</returns>
        internal async Task<(int Code, string Output, string Error)> RunAsync(bool freshBuild, params string[] arguments)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = sourceRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add("run");
            start.ArgumentList.Add(freshBuild ? "--no-cache" : "--no-build");
            if (freshBuild)
            {
                start.ArgumentList.Add("--disable-build-servers");
            }

            start.ArgumentList.Add("--artifacts-path");
            start.ArgumentList.Add(artifacts);
            start.ArgumentList.Add(path);
            start.ArgumentList.Add("--");
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            start.Environment["RPF_AGENT_WORK_ROOT"] = root;
            _ = start.Environment.Remove("RPF_AGENT_WORK_SHARED");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start real file CLI fixture.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            var code = await ExitAsync(process);
            await Task.WhenAll(output, error);
            return (code, await output, await error);
        }
    }
}
