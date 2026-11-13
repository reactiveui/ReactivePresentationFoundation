// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks compiled string indexers whose keys contain markup option delimiters.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>Retains the complete constant string key through the shared Binding tokenizer.</summary>
    /// <param name="key">The constant dictionary key.</param>
    /// <param name="namedPath">Whether the path uses an explicit Path assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("a,b", false)]
    [Arguments("a=b", false)]
    [Arguments("a,b=c", true)]
    [Arguments("a}b", false)]
    public async Task StringIndexerProtectsMarkupDelimiters(string key, bool namedPath)
    {
        var path = $"Map['{key}'].City";
        using var fixture = new Fixture($"<TextBlock Text=\"{{q:Bind {(namedPath ? "Path=" : string.Empty)}{path}, FallbackValue=missing}}\" />");
        var generated = fixture.Compile();

        await Assert.That(generated).Contains($"[{XamlSyntax.Quote(key)}]");
        await Assert.That(generated).Contains("FallbackValue = \"missing\"");
    }
}
