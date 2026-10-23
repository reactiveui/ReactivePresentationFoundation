// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks merge handoffs against the change introduced to the first parent.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Checks owned merge changes are accepted while unrelated merges remain rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MergeCommitHandoffsValidateFirstParentOwnedChanges()
    {
        const string ConfigCommand = "config";
        const string CommitCommand = "commit";
        const string CheckoutCommand = "checkout";
        const string MessageOption = "-m";
        const string ItemId = "one";
        var root = CreateFixture();
        try
        {
            _ = Git(root, "init");
            _ = Git(root, ConfigCommand, "user.name", "AgentWorkTests");
            _ = Git(root, ConfigCommand, "user.email", "agentwork@example.invalid");
            _ = Git(root, ConfigCommand, "commit.gpgsign", "false");
            _ = Git(root, ConfigCommand, "core.hooksPath", ".git/no-hooks");
            _ = Git(root, "add", ".agents/work-items.json");
            _ = Git(root, CommitCommand, MessageOption, "Initialize queue");
            var branch = Git(root, "branch", "--show-current");
            _ = Git(root, CheckoutCommand, "-b", "owned");
            _ = Directory.CreateDirectory(Path.Combine(root, "src"));
            await File.WriteAllTextAsync(Path.Combine(root, "src", "feature.txt"), "tested owned change");
            _ = Git(root, "add", "src/feature.txt");
            _ = Git(root, CommitCommand, MessageOption, "Implement owned feature");
            _ = Git(root, CheckoutCommand, branch);
            _ = Git(root, "merge", "--no-ff", "owned", MessageOption, "Merge owned feature");
            var ownedMerge = Git(root, "rev-parse", "HEAD");
            var work = new AgentWork(root, Path.Combine(root, SharedDirectory));
            var claim = work.Execute(ClaimCommand, FirstOwner, "one");
            var token = claim[nameof(claim)]![TokenKey]!.GetValue<string>();
            _ = work.Execute("checkpoint", FirstOwner, ItemId, token, ownedMerge, "Owned merge", "TUnit evidence", "Verify next merge");
            _ = Git(root, CheckoutCommand, "-b", "unrelated");
            await File.WriteAllTextAsync(Path.Combine(root, "outside.txt"), "unrelated change");
            _ = Git(root, "add", "outside.txt");
            _ = Git(root, CommitCommand, MessageOption, "Change unrelated path");
            _ = Git(root, CheckoutCommand, branch);
            _ = Git(root, "merge", "--no-ff", "unrelated", MessageOption, "Merge unrelated path");
            var unrelatedMerge = Git(root, "rev-parse", "HEAD");
            await Assert.That(Rejected(() => work.Execute("checkpoint", FirstOwner, ItemId, token, unrelatedMerge, "Unrelated merge", "evidence", "next"))).IsTrue();
            _ = work.Execute("complete", FirstOwner, ItemId, token, ownedMerge, "Owned merge complete", "TUnit evidence");
            await Assert.That(work.Execute("list")[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo("complete");
        }
        finally
        {
            DeleteFixture(root);
        }
    }
}
