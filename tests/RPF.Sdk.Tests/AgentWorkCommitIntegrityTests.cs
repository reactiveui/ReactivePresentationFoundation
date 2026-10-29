// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks implementation ownership against original immutable Git objects.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>The directory outside the fixture's implementation ownership.</summary>
    private const string IntegrityUnownedDirectory = "outside";

    /// <summary>The repository path outside the fixture's implementation ownership.</summary>
    private const string IntegrityUnownedPath = "outside/unowned.txt";

    /// <summary>A replacement commit or graft cannot disguise an implementation's unowned path.</summary>
    /// <param name="forgery">The local history overlay.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("replacement")]
    [Arguments("graft")]
    public async Task MigrationImplementationCannotForgeOwnedChangedPaths(string forgery)
    {
        var root = CreateFixture();
        try
        {
            _ = Git(root, "init");
            _ = Directory.CreateDirectory(Path.Combine(root, "src"));
            _ = Directory.CreateDirectory(Path.Combine(root, IntegrityUnownedDirectory));
            await File.WriteAllTextAsync(Path.Combine(root, "src", "implementation.txt"), "original owned content");
            await File.WriteAllTextAsync(Path.Combine(root, IntegrityUnownedDirectory, RemoteUnownedFile), "original unowned content");
            CommitRemotePaths(root, ".agents/work-items.json", RemoteImplementationPath, IntegrityUnownedPath);
            var original = Git(root, RemoteRevision, "HEAD");
            await File.WriteAllTextAsync(Path.Combine(root, IntegrityUnownedDirectory, RemoteUnownedFile), "unowned implementation");
            CommitRemotePaths(root, IntegrityUnownedPath);
            var implementation = Git(root, RemoteRevision, "HEAD");
            _ = Git(root, "switch", "--detach", original);
            await File.WriteAllTextAsync(Path.Combine(root, "src", "implementation.txt"), "owned disguise");
            if (forgery == "graft")
            {
                await File.WriteAllTextAsync(Path.Combine(root, IntegrityUnownedDirectory, RemoteUnownedFile), "unowned implementation");
                CommitRemotePaths(root, RemoteImplementationPath, IntegrityUnownedPath);
            }
            else
            {
                CommitRemotePaths(root, RemoteImplementationPath);
            }

            var disguise = Git(root, RemoteRevision, "HEAD");
            _ = Git(root, "switch", "--detach", implementation);
            if (forgery == "graft")
            {
                await File.WriteAllTextAsync(Path.Combine(root, ".git", "info", "grafts"), $"{implementation} {disguise}\n");
            }
            else
            {
                _ = Git(root, "replace", implementation, disguise);
            }

            // Demonstrate the actual ownership forgery with the fixture's ordinary Git
            // runner before requiring the production verifier to ignore the overlay.
            var forged = Git(root, "diff-tree", "--root", "--no-commit-id", "--name-only", "--no-renames", "-r", implementation);
            await Assert.That(forged).IsEqualTo(RemoteImplementationPath);
            var shared = Path.Combine(root, SharedDirectory);
            var work = new AgentWork(root, shared);
            var claim = work.Execute(ClaimCommand, FirstOwner, "one");
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var statePath = Path.Combine(shared, "state.json");
            var originalState = await File.ReadAllTextAsync(statePath);
            var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
            var originalQueue = await File.ReadAllTextAsync(queuePath);
            await Assert.That(Rejected(() => work.Execute("checkpoint", FirstOwner, "one", token, implementation, "forged", "not valid", "continue"))).IsTrue();
            await Assert.That(Rejected(() => work.Execute(CompleteCommand, FirstOwner, "one", token, implementation, "forged", "not valid"))).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(originalState);
            await Assert.That(await File.ReadAllTextAsync(queuePath)).IsEqualTo(originalQueue);
        }
        finally
        {
            DeleteFixture(root);
        }
    }
}
