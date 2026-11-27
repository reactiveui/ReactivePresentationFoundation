// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that a splash screen image that the RPF SDK embedded as a manifest resource is found without a generated resource set.</summary>
public sealed class SplashScreenEmbeddedResourceTests
{
    /// <summary>The lower-case relative path of the embedded fixture, as the SDK writes it into the resource name.</summary>
    private const string FixtureName = "fixture.txt";

    /// <summary>A resource with the SDK name is read from the manifest before the generated resources are consulted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedImageIsFoundBeforeTheGeneratedResources()
    {
        var provider = SplashScreenResources.CreateForAssembly(typeof(SplashScreenEmbeddedResourceTests).Assembly);

        await using var stream = provider.GetStream(FixtureName, CultureInfo.InvariantCulture);
        using var reader = new StreamReader(stream!, Encoding.UTF8);

        await Assert.That(stream).IsNotNull();
        await Assert.That(await reader.ReadToEndAsync()).IsEqualTo("splash");
    }

    /// <summary>A name without an embedded resource still reports the missing generated resource set of the assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameWithoutEmbeddedImageFallsBackToTheGeneratedResources()
    {
        var provider = SplashScreenResources.CreateForAssembly(typeof(SplashScreenEmbeddedResourceTests).Assembly);

        Exception? error = null;
        try
        {
            await using var stream = provider.GetStream("absent.png", CultureInfo.InvariantCulture);
        }
        catch (System.Resources.MissingManifestResourceException missing)
        {
            error = missing;
        }

        await Assert.That(error).IsNotNull();
    }
}
