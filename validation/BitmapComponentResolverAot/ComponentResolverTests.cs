// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;
using System.Windows.Media;
using RPF.BitmapComponentFixture;

namespace RPF.BitmapComponentResolverAot;

/// <summary>Checks component assembly and resource lookup with a statically rooted fixture.</summary>
public sealed class ComponentResolverTests
{
    /// <summary>Resolves the rooted versioned component and opens its generated image resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootedComponentResourceResolves()
    {
        const byte BmpFirstByte = 0x42;
        var selected = ApplicationComponentAssembly.Resolve("RPF.BitmapComponentFixture;v1.2.3.4;component");
        var expected = typeof(ComponentResourceMarker).Assembly;
        await Assert.That(selected).IsSameReferenceAs(expected);
        var manager = new ResourceManager("RPF.BitmapComponentFixture.g", selected);
        await using var stream = manager.GetStream("rpf-generated-image.bmp", CultureInfo.InvariantCulture);
        await Assert.That(stream).IsNotNull();
        await Assert.That(stream!.ReadByte()).IsEqualTo(BmpFirstByte);
    }
}
