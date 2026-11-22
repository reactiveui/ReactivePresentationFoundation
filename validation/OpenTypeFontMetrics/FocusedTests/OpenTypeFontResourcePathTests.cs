// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded application font-resource URI escapes.</summary>
public sealed class OpenTypeFontResourcePathTests
{
    /// <summary>Accepts supported name characters and valid UTF-8 while rejecting other or malformed escapes.</summary>
    /// <param name="path">The escaped resource path.</param>
    /// <param name="unsupported">Whether the path must be rejected.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("plain/font.ttf", false)]
    [Arguments("a%20b/font.ttf", false)]
    [Arguments("caf%C3%A9/font.ttf", false)]
    [Arguments("%E2%82%AC/font.ttf", false)]
    [Arguments("%F0%9F%98%80/font.ttf", false)]
    [Arguments("%2Ffont.ttf", true)]
    [Arguments("%23font.ttf", false)]
    [Arguments("%25font.ttf", false)]
    [Arguments("%3Ffont.ttf", false)]
    [Arguments("%3Bfont.ttf", true)]
    [Arguments("%C0%AF/font.ttf", true)]
    [Arguments("%E2%82/font.ttf", true)]
    [Arguments("%ED%A0%80/font.ttf", true)]
    [Arguments("%F4%90%80%80/font.ttf", true)]
    [Arguments("%FG/font.ttf", true)]
    public async Task ChecksEscapedResourcePaths(string path, bool unsupported) =>
        await Assert.That(OpenTypeFontResourcePath.HasUnsupportedEscape(path)).IsEqualTo(unsupported);

    /// <summary>Image and profile paths allow escaped semicolons without broadening font path handling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllowsSemicolonForImagePathsOnly()
    {
        const string Path = "folder/name%3bpart.icc";
        await Assert.That(OpenTypeFontResourcePath.HasUnsupportedEscape(Path)).IsTrue();
        await Assert.That(OpenTypeFontResourcePath.HasUnsupportedEscape(Path, allowSemicolon: true)).IsFalse();
        await Assert.That(OpenTypeFontResourcePath.HasUnsupportedEscape("folder/%2fpart.icc", allowSemicolon: true)).IsTrue();
    }
}
