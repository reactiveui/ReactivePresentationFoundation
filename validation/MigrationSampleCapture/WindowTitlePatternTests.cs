// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MigrationSampleCapture;

namespace MigrationSampleCapture.Tests;

/// <summary>Exercises PowerShell-style window title patterns.</summary>
public sealed class WindowTitlePatternTests
{
    /// <summary>Matches entire titles using wildcards, character classes, and escapes.</summary>
    /// <param name="pattern">The title pattern.</param>
    /// <param name="title">The title to match.</param>
    /// <param name="expected">Whether the title should match.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("Sample", "sample", true)]
    [Arguments("Sample", "My Sample", false)]
    [Arguments("Sample*", "Sample", true)]
    [Arguments("Sample*", "Sample Window", true)]
    [Arguments("S?mple", "Sample", true)]
    [Arguments("S?mple", "Smple", false)]
    [Arguments("Window [abc]", "Window B", true)]
    [Arguments("Window [abc]", "Window d", false)]
    [Arguments("Window [a-c]", "Window B", true)]
    [Arguments("Window [a-c]", "Window d", false)]
    [Arguments("Window []]", "Window ]", true)]
    [Arguments("Window [[]", "Window [", true)]
    [Arguments("Window [a`-c]", "Window -", true)]
    [Arguments("Window [a`-c]", "Window b", false)]
    [Arguments("Window `*`?`[`]``", "Window *?[]`", true)]
    [Arguments("Window `*", "Window other", false)]
    public async Task IsMatchMatchesPowerShellWildcardPatterns(string pattern, string title, bool expected)
    {
        WindowTitlePattern.Validate(pattern);
        await Assert.That(WindowTitlePattern.IsMatch(pattern, title)).IsEqualTo(expected);
    }

    /// <summary>Rejects malformed character classes before capture starts.</summary>
    /// <param name="pattern">The invalid title pattern.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("[abc")]
    [Arguments("[]")]
    [Arguments("[z-a]")]
    public async Task ValidateRejectsMalformedCharacterClasses(string pattern) =>
        await Assert.That(() => WindowTitlePattern.Validate(pattern)).Throws<ArgumentException>();
}
