// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents.Serialization;

/// <summary>Describes the metadata and assembly identity of a document serializer.</summary>
public sealed class SerializerDescriptor
{
    /// <summary>Initializes a new instance of the <see cref="SerializerDescriptor"/> class.</summary>
    /// <param name="factory">The validated serializer factory.</param>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "SingleFile",
        "IL3000",
        Justification = "The WPF contract exposes the factory assembly's exact Assembly.Location value. " +
            "An empty value is correct for bundled and Native AOT assemblies; substituting an application path would change the contract.")]
    private SerializerDescriptor(ISerializerFactory factory)
    {
        DisplayName = factory.DisplayName;
        ManufacturerName = factory.ManufacturerName;
        ManufacturerWebsite = factory.ManufacturerWebsite;
        DefaultFileExtension = factory.DefaultFileExtension;
        var factoryType = factory.GetType();
        AssemblyName = factoryType.Assembly.FullName!;
        AssemblyPath = factoryType.Assembly.Location;
        AssemblyVersion = factoryType.Assembly.GetName().Version!;
        FactoryInterfaceName = factoryType.FullName!;
        WinFXVersion = typeof(Button).Assembly.GetName().Version!;
    }

    /// <summary>Gets the serializer display name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the serializer manufacturer name.</summary>
    public string ManufacturerName { get; }

    /// <summary>Gets the manufacturer website.</summary>
    public Uri ManufacturerWebsite { get; }

    /// <summary>Gets the default extension of serialized files.</summary>
    public string DefaultFileExtension { get; }

    /// <summary>Gets the full identity of the factory assembly.</summary>
    public string AssemblyName { get; }

    /// <summary>Gets the location of the factory assembly.</summary>
    public string AssemblyPath { get; }

    /// <summary>Gets the full name of the factory implementation type.</summary>
    public string FactoryInterfaceName { get; }

    /// <summary>Gets the factory assembly version.</summary>
    public Version AssemblyVersion { get; }

    /// <summary>Gets the presentation framework assembly version.</summary>
    public Version WinFXVersion { get; }

    /// <summary>Gets a value indicating whether the serializer can be loaded.</summary>
    public bool IsLoadable => true;

    /// <summary>Creates a descriptor from an instantiated serializer factory.</summary>
    /// <param name="factoryInstance">The serializer factory.</param>
    /// <returns>The descriptor containing a snapshot of the factory metadata.</returns>
    public static SerializerDescriptor CreateFromFactoryInstance(ISerializerFactory factoryInstance)
    {
        ArgumentNullException.ThrowIfNull(factoryInstance);
        if (factoryInstance.DisplayName is null)
        {
            throw new ArgumentException("The serializer factory provided DisplayName 'null'.");
        }

        if (factoryInstance.ManufacturerName is null)
        {
            throw new ArgumentException("The serializer factory provided ManufacturerName 'null'.");
        }

        if (factoryInstance.ManufacturerWebsite is null)
        {
            throw new ArgumentException("The serializer factory provided ManufacturerWebsite 'null'.");
        }

        if (factoryInstance.DefaultFileExtension is null)
        {
            throw new ArgumentException("The serializer factory provided DefaultFileExtension 'null'.");
        }

        return new(factoryInstance);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        obj is SerializerDescriptor descriptor &&
        descriptor.DisplayName == DisplayName &&
        descriptor.AssemblyName == AssemblyName &&
        descriptor.AssemblyPath == AssemblyPath &&
        descriptor.FactoryInterfaceName == FactoryInterfaceName &&
        descriptor.DefaultFileExtension == DefaultFileExtension &&
        descriptor.AssemblyVersion == AssemblyVersion &&
        descriptor.WinFXVersion == WinFXVersion;

    /// <inheritdoc/>
    public override int GetHashCode() =>
        $"{DisplayName}/{AssemblyName}/{AssemblyPath}/{FactoryInterfaceName}/{AssemblyVersion}/{WinFXVersion}".GetHashCode();
}
