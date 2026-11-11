// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies installed-serializer discovery and writer creation guards.</summary>
public sealed class SerializerProviderTests
{
    /// <summary>Verifies writer creation validates arguments and rejects serializers that are not installed.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RejectsInvalidAndUninstalledSerializers()
    {
        var provider = new SerializerProvider();
        await Assert.That(provider.InstalledSerializers).IsNotNull();

        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new UninstalledFactory());
        await using var stream = new MemoryStream();
        await Assert.That(() => provider.CreateSerializerWriter(descriptor, stream)).Throws<ArgumentException>();
        await Assert.That(() => provider.CreateSerializerWriter(null!, stream)).Throws<ArgumentNullException>();
        await Assert.That(() => provider.CreateSerializerWriter(descriptor, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies registration rejects a null descriptor.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RegistrationRejectsNullDescriptor()
    {
        await Assert.That(static () => SerializerProvider.RegisterSerializer(null!, false)).Throws<ArgumentNullException>();
        await Assert.That(static () => SerializerProvider.UnregisterSerializer(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Provides a factory that is never registered.</summary>
    private sealed class UninstalledFactory : ISerializerFactory
    {
        /// <inheritdoc/>
        public string DisplayName => "Uninstalled";

        /// <inheritdoc/>
        public string ManufacturerName => "Maker";

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => new("https://example.com/");

        /// <inheritdoc/>
        public string DefaultFileExtension => ".none";

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(Stream stream) => null!;
    }
}
