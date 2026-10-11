// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native plain-text stream paragraph boundaries separately from ordinary Text assignment.</summary>
public sealed class TextBlockPhysicalPlainTextLoadTests
{
    /// <summary>Retains native terminal sentinels and literal inline separator characters.</summary>
    /// <param name="input">The UTF-8 plain-text stream.</param>
    /// <param name="expected">The native physical document text.</param>
    /// <param name="blocks">The native paragraph count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", "", 0)]
    [Arguments("a", "a\r\n", 1)]
    [Arguments("a\r\n", "a\r\n", 1)]
    [Arguments("a\n", "a\r\n", 1)]
    [Arguments("a\r", "a\r\r\n", 1)]
    [Arguments("a\r\n\r\n", "a\r\n\r\n", 2)]
    [Arguments("\r\n", "\r\n", 1)]
    [Arguments("\n", "\r\n", 1)]
    [Arguments("a\n\nb\n", "a\r\n\r\nb\r\n", 3)]
    [Arguments("a\r\nb\r\n", "a\r\nb\r\n", 2)]
    [Arguments("a\u2028b", "a\u2028b\r\n", 1)]
    [Arguments("a\u2029b", "a\u2029b\r\n", 1)]
    public async Task PlainTextLoadPreservesNativePhysicalParagraphs(string input, string expected, int blocks)
    {
        var document = new FlowDocument();
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Text);

        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(expected);
        await Assert.That(document.Blocks.Count).IsEqualTo(blocks);
    }
}
