// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the native zero-face fragment syntax and malformed-fragment errors.</summary>
public sealed class GlyphTypefaceFragmentContractTests
{
    /// <summary>Empty or zero-padded fragments identify the ordinary first face.</summary>
    /// <param name="fragment">The original face fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#")]
    [Arguments("#000")]
    public async Task ZeroFaceFragmentsAreAccepted(string fragment)
    {
        var source = await CreateSource(fragment);
        var face = new GlyphTypeface(source);
        await Assert.That(ReferenceEquals(face.FontUri, source)).IsTrue();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
    }

    /// <summary>Unsupported numeric syntax preserves the native argument and message.</summary>
    /// <param name="fragment">The malformed face fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#+0")]
    [Arguments("#-0")]
    [Arguments("# 0")]
    [Arguments("#0.0")]
    [Arguments("#2147483648")]
    public async Task InvalidFaceFragmentsPreserveNativeError(string fragment)
    {
        var source = await CreateSource(fragment);
        var error = await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("fontUri");
        await Assert.That(error.Message).IsEqualTo("Font face index must be greater than or equal to zero. (Parameter 'fontUri')");
    }

    /// <summary>Writes a complete independent font in a unique native-cache directory.</summary>
    /// <param name="fragment">The original URI fragment.</param>
    /// <returns>The absolute font URI.</returns>
    private static async Task<Uri> CreateSource(string fragment)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-fragment-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttf");
        await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.Create());
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new(new Uri(path).AbsoluteUri + fragment);
    }
}
