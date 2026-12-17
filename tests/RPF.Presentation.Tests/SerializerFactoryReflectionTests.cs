// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Checks that a plug-in serializer factory is only loaded by name while reflection discovery is enabled.</summary>
[NotInParallel]
public sealed class SerializerFactoryReflectionTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>With reflection discovery on, the factory is created from the persisted assembly path and type name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryIsCreatedByNameWhenReflectionIsOn()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new ProbeFactory());
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            await Assert.That(CreateFactory(descriptor)).IsTypeOf<ProbeFactory>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, the factory is unavailable instead of being loaded by name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryIsUnavailableWhenReflectionIsOff()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new ProbeFactory());
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(CreateFactory(descriptor)).IsNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Calls the internal factory creation of a descriptor, which the serializer provider uses.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The factory, or null.</returns>
    private static object? CreateFactory(SerializerDescriptor descriptor) =>
        typeof(SerializerDescriptor).GetMethod("CreateSerializerFactory", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(descriptor, null);

    /// <summary>A factory with fixed metadata.</summary>
    public sealed class ProbeFactory : ISerializerFactory
    {
        /// <inheritdoc/>
        public string DisplayName => "Probe";

        /// <inheritdoc/>
        public string ManufacturerName => "Probe maker";

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => new("https://example.com/");

        /// <inheritdoc/>
        public string DefaultFileExtension => ".probe";

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(Stream stream) => throw new NotSupportedException();
    }
}
