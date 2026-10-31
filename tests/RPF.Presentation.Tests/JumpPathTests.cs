// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="JumpPath"/> and its <see cref="JumpItem"/> base.</summary>
public sealed class JumpPathTests
{
    /// <summary>Verifies that a new path has no path or category.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task NewPathHasNoPathOrCategory()
    {
        var jumpPath = new JumpPath();

        await Assert.That(jumpPath.Path).IsNull();
        await Assert.That(jumpPath.CustomCategory).IsNull();
    }

    /// <summary>Verifies that the path and category round trip.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task PathAndCategoryRoundTrip()
    {
        var jumpPath = new JumpPath { Path = @"C:\Docs\report.txt", CustomCategory = "Recent" };

        await Assert.That(jumpPath.Path).IsEqualTo(@"C:\Docs\report.txt");
        await Assert.That(jumpPath.CustomCategory).IsEqualTo("Recent");
    }

    /// <summary>Verifies that JumpPath derives from the abstract JumpItem.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task DerivesFromAbstractJumpItem()
    {
        await Assert.That(typeof(JumpItem).IsAbstract).IsTrue();
        await Assert.That(typeof(JumpPath).BaseType).IsEqualTo(typeof(JumpItem));
    }
}
