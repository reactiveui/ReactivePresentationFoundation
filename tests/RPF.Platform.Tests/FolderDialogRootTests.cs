// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks the lexical root policy used by native folder dialogs.</summary>
public sealed class FolderDialogRootTests
{
    /// <summary>The prefix for test-owned temporary directories.</summary>
    private const string TemporaryPrefix = "rpf-folder-root-";

    /// <summary>The relative name of an in-root child.</summary>
    private const string Child = "child";

    /// <summary>The relative name of an out-of-root directory.</summary>
    private const string Outside = "outside";

    /// <summary>Root and descendants are accepted, but sibling prefixes and traversal outside are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainsChecksDirectoryBoundariesAndNormalizesTraversal()
    {
        var temporary = Directory.CreateTempSubdirectory(TemporaryPrefix);
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(temporary.FullName, "root")).FullName;
            var policy = new FolderDialogRoot(Path.Combine(root, "."));

            await Assert.That(policy.Root).IsEqualTo(root);
            await Assert.That(policy.Contains(root)).IsTrue();
            await Assert.That(policy.Contains(Path.Combine(root, Child))).IsTrue();
            await Assert.That(policy.Contains(Path.Combine(root, Child, "..", "inside"))).IsTrue();
            await Assert.That(policy.Contains($"{root}-sibling")).IsFalse();
            await Assert.That(policy.Contains(Path.Combine(root, "..", Outside))).IsFalse();
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>Every selected path must be within the root and at least one path must be selected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllowsAllRequiresNonemptySelectionEntirelyWithinRoot()
    {
        var temporary = Directory.CreateTempSubdirectory(TemporaryPrefix);
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(temporary.FullName, "root")).FullName;
            var policy = new FolderDialogRoot(root);
            var child = Path.Combine(root, Child);
            var outside = Path.Combine(temporary.FullName, Outside);

            await Assert.That(policy.AllowsAll([])).IsFalse();
            await Assert.That(policy.AllowsAll([root, child])).IsTrue();
            await Assert.That(policy.AllowsAll([child, outside])).IsFalse();
            await Assert.That(policy.AllowsAll([outside, child])).IsFalse();
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>The first existing in-root hint is selected, with the root as fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChooseInitialUsesFirstExistingContainedDirectoryOrRoot()
    {
        var temporary = Directory.CreateTempSubdirectory(TemporaryPrefix);
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(temporary.FullName, "root")).FullName;
            var first = Directory.CreateDirectory(Path.Combine(root, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root, "second")).FullName;
            var outside = Directory.CreateDirectory(Path.Combine(temporary.FullName, Outside)).FullName;
            var missing = Path.Combine(root, "missing");
            var policy = new FolderDialogRoot(root);

            await Assert.That(policy.ChooseInitial(outside, missing, first, second)).IsEqualTo(first);
            await Assert.That(policy.ChooseInitial(second, first)).IsEqualTo(second);
            await Assert.That(policy.ChooseInitial(outside, missing)).IsEqualTo(root);
            await Assert.That(policy.ChooseInitial()).IsEqualTo(root);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>Containment is lexical and does not provide a security boundary against symbolic links.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SymbolicLinkToOutsideIsStillLexicallyContained()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This test creates a Unix symbolic link without requiring Windows developer mode.");
            return;
        }

        var temporary = Directory.CreateTempSubdirectory(TemporaryPrefix);
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(temporary.FullName, "root")).FullName;
            var outside = Directory.CreateDirectory(Path.Combine(temporary.FullName, Outside)).FullName;
            var link = Path.Combine(root, "link");
            _ = Directory.CreateSymbolicLink(link, outside);
            var policy = new FolderDialogRoot(root);

            await Assert.That(policy.Contains(link)).IsTrue();
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
