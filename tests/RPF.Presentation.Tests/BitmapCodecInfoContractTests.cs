// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Tests the WPF contract for derived bitmap codec information.</summary>
public sealed class BitmapCodecInfoContractTests
{
    /// <summary>Base getters require a concrete codec implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseGettersThrowNotImplementedException()
    {
        var info = new EmptyCodecInfo();
        await Assert.That(() => info.Author).Throws<NotImplementedException>();
        await Assert.That(() => info.ContainerFormat).Throws<NotImplementedException>();
        await Assert.That(() => info.DeviceManufacturer).Throws<NotImplementedException>();
        await Assert.That(() => info.DeviceModels).Throws<NotImplementedException>();
        await Assert.That(() => info.FileExtensions).Throws<NotImplementedException>();
        await Assert.That(() => info.FriendlyName).Throws<NotImplementedException>();
        await Assert.That(() => info.MimeTypes).Throws<NotImplementedException>();
        await Assert.That(() => info.SpecificationVersion).Throws<NotImplementedException>();
        await Assert.That(() => info.SupportsAnimation).Throws<NotImplementedException>();
        await Assert.That(() => info.SupportsLossless).Throws<NotImplementedException>();
        await Assert.That(() => info.SupportsMultipleFrames).Throws<NotImplementedException>();
        await Assert.That(() => info.Version).Throws<NotImplementedException>();
    }

    /// <summary>Overrides are dispatched through the base type.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task DerivedGetterOverridesAreUsed()
    {
        BitmapCodecInfo info = new NamedCodecInfo();
        await Assert.That(info.FriendlyName).IsEqualTo("codec");
    }

    /// <summary>Exposes the inherited base implementation.</summary>
    private sealed class EmptyCodecInfo : BitmapCodecInfo;

    /// <summary>Provides one overridden codec property.</summary>
    private sealed class NamedCodecInfo : BitmapCodecInfo
    {
        /// <inheritdoc/>
        public override string FriendlyName => "codec";
    }
}
