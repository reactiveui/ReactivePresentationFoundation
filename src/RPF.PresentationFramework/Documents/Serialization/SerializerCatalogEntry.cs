// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents.Serialization;

/// <summary>Stores serializer metadata without loading or executing a plug-in.</summary>
internal sealed class SerializerCatalogEntry
{
    /// <summary>The immutable copied metadata values.</summary>
    private readonly Dictionary<string, string> _values;

    /// <summary>The persisted identity retained when localized display metadata changes.</summary>
    private readonly string? _registrationKey;

    /// <summary>Initializes a new instance of the <see cref="SerializerCatalogEntry"/> class.</summary>
    /// <param name="values">The ten required string values.</param>
    /// <param name="registrationKey">The original registration identity, or null to derive it from metadata.</param>
    internal SerializerCatalogEntry(IReadOnlyDictionary<string, string> values, string? registrationKey = null)
    {
        _registrationKey = registrationKey;
        _values = [with(comparer: StringComparer.Ordinal)];
        foreach (var name in ValueNames)
        {
            _values.Add(name, values[name]);
        }
    }

    /// <summary>Gets the value names used by the WPF serializer registry contract.</summary>
    internal static IReadOnlyList<string> ValueNames { get; } = Array.AsReadOnly(
    [
        "uiLanguage", "displayName", "manufacturerName", "manufacturerWebsite", "defaultFileExtension",
        "assemblyName", "assemblyPath", "factoryInterfaceName", "assemblyVersion", "winFXVersion",
    ]);

    /// <summary>Gets the original registration key, including WPF's literal slash separators.</summary>
    internal string Key => _registrationKey ?? $"{this["displayName"]}/{this["assemblyName"]}/{this["assemblyVersion"]}/{this["winFXVersion"]}";

    /// <summary>Gets a stored value without parsing or activating a factory.</summary>
    /// <param name="name">The WPF registry value name.</param>
    /// <returns>The exact stored string, including empty values.</returns>
    internal string this[string name] => _values[name];

    /// <summary>Creates the exception used for an existing registration.</summary>
    /// <param name="registrationKey">The identity that is already registered.</param>
    /// <returns>The WPF exception, including its unformatted resource text.</returns>
    internal static ArgumentException AlreadyRegistered(string registrationKey) => new("Cannot replace existing plug-in serializer '{0}' because it is already registered.", registrationKey);

    /// <summary>Creates the exception used for a missing registration.</summary>
    /// <param name="registrationKey">The identity that was not registered.</param>
    /// <returns>The WPF exception, including its unformatted resource text.</returns>
    internal static ArgumentException NotRegistered(string registrationKey) => new("Cannot unregister plug-in serializer '{0}' because it is not registered.", registrationKey);
}
