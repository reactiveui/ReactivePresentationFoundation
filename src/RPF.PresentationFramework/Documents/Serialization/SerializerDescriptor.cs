// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;

namespace System.Windows.Documents.Serialization;

/// <summary>Describes the metadata and assembly identity of a document serializer.</summary>
public sealed class SerializerDescriptor
{
    /// <summary>The persisted assembly path value name.</summary>
    private const string AssemblyPathValue = "assemblyPath";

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
        IsLoadable = true;
    }

    /// <summary>Initializes a new instance of the <see cref="SerializerDescriptor"/> class from persisted metadata.</summary>
    /// <param name="entry">The persisted registration whose values are all nonempty.</param>
    /// <param name="isLoadable">Whether the persisted versions match the running framework and plug-in assembly.</param>
    /// <param name="localized">A factory supplying current-language metadata, or null to keep the persisted text.</param>
    private SerializerDescriptor(SerializerCatalogEntry entry, bool isLoadable, ISerializerFactory? localized)
    {
        DisplayName = localized?.DisplayName ?? entry["displayName"];
        ManufacturerName = localized?.ManufacturerName ?? entry["manufacturerName"];
        ManufacturerWebsite = localized?.ManufacturerWebsite ?? new(entry["manufacturerWebsite"]);
        DefaultFileExtension = localized?.DefaultFileExtension ?? entry["defaultFileExtension"];
        AssemblyName = entry["assemblyName"];
        AssemblyPath = entry[AssemblyPathValue];
        FactoryInterfaceName = entry["factoryInterfaceName"];
        AssemblyVersion = new(entry["assemblyVersion"]);
        WinFXVersion = new(entry["winFXVersion"]);
        IsLoadable = isLoadable;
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
    public bool IsLoadable { get; }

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

    /// <summary>Hydrates a descriptor from a persisted registration without activating its factory unless the UI language changed.</summary>
    /// <param name="entry">The persisted registration.</param>
    /// <param name="catalog">The catalog updated when localized metadata is refreshed.</param>
    /// <returns>The descriptor, or null when a required value is empty.</returns>
    internal static SerializerDescriptor? FromCatalogEntry(SerializerCatalogEntry entry, ISerializerCatalog catalog)
    {
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            if (entry[name].Length == 0)
            {
                return null;
            }
        }

        var localized = entry["uiLanguage"] == CultureInfo.CurrentUICulture.Name
            ? null
            : TryCreateFactory(entry[AssemblyPathValue], entry["factoryInterfaceName"]);
        var descriptor = new SerializerDescriptor(entry, IsCurrent(entry), localized);
        if (localized is not null)
        {
            SerializerCatalogRegistration.Overwrite(catalog, entry.Key, descriptor);
        }

        return descriptor;
    }

    /// <summary>Loads the plug-in assembly and instantiates its factory.</summary>
    /// <returns>The factory, or null when the type is missing or is not a serializer factory.</returns>
    /// <exception cref="FileNotFoundException">The assembly file is missing.</exception>
    internal ISerializerFactory? CreateSerializerFactory() => CreateFactory(AssemblyPath, FactoryInterfaceName);

    /// <summary>Checks the persisted versions against the running framework and the plug-in assembly identity without loading it.</summary>
    /// <param name="entry">The persisted registration.</param>
    /// <returns>True when the plug-in can be loaded by this framework version.</returns>
    private static bool IsCurrent(SerializerCatalogEntry entry)
    {
        if (!Version.TryParse(entry["winFXVersion"], out var winFx) || winFx != typeof(Button).Assembly.GetName().Version)
        {
            return false;
        }

        try
        {
            return Version.TryParse(entry["assemblyVersion"], out var assembly) &&
                System.Reflection.AssemblyName.GetAssemblyName(entry[AssemblyPathValue]).Version == assembly;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or ArgumentException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Creates a factory for metadata refresh, treating an unloadable plug-in as unavailable.</summary>
    /// <param name="assemblyPath">The plug-in assembly path.</param>
    /// <param name="factoryName">The factory type name.</param>
    /// <returns>The factory, or null when it cannot be created.</returns>
    private static ISerializerFactory? TryCreateFactory(string assemblyPath, string factoryName)
    {
        try
        {
            return CreateFactory(assemblyPath, factoryName);
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or MissingMethodException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Loads a plug-in assembly and instantiates the named factory, which is only possible while reflection discovery is enabled.</summary>
    /// <param name="assemblyPath">The plug-in assembly path.</param>
    /// <param name="factoryName">The factory type name.</param>
    /// <returns>The factory, or null when the type is missing, is not a serializer factory, or reflection discovery is off.</returns>
    private static ISerializerFactory? CreateFactory(string assemblyPath, string factoryName) =>
        RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled ? CreateFactoryWithReflection(assemblyPath, factoryName) : null;

    /// <summary>Loads a plug-in assembly by path and instantiates the named factory.</summary>
    /// <param name="assemblyPath">The plug-in assembly path.</param>
    /// <param name="factoryName">The factory type name.</param>
    /// <returns>The factory, or null when the type is missing or is not a serializer factory.</returns>
    [RequiresUnreferencedCode("WPF plug-in serializers are discovered by name at run time, so the factory type must be preserved by the plug-in's host.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "SES1402", Justification = "The WPF contract loads the registered plug-in from its persisted path; " +
        "the registry or catalog is the trust boundary.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2486", Justification = "WPF loads registered serializers with LoadFrom " +
        "because only the path, not a full display name, is persisted.")]
    private static ISerializerFactory? CreateFactoryWithReflection(string assemblyPath, string factoryName) =>
        Assembly.LoadFrom(assemblyPath).CreateInstance(factoryName) as ISerializerFactory;
}
