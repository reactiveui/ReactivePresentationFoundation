// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies a typed local value with a default and synchronous change callback.</summary>
public sealed class DependencyProperty
{
    /// <summary>Initializes a new instance of the <see cref="DependencyProperty"/> class.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <param name = "metadata">The metadata value.</param>
    private DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata metadata)
    {
        Name = name;
        PropertyType = propertyType;
        OwnerType = ownerType;
        DefaultMetadata = metadata;
        Storage = new(name, metadata.DefaultValue);
    }

    /// <summary>Gets the name.</summary>
    public string Name { get; }

    /// <summary>Gets the property type.</summary>
    public Type PropertyType { get; }

    /// <summary>Gets the owner type.</summary>
    public Type OwnerType { get; }

    /// <summary>Gets the default metadata.</summary>
    public PropertyMetadata DefaultMetadata { get; }

    /// <summary>Gets the storage.</summary>
    internal ReactiveProperty<object?> Storage { get; }

    /// <summary>Performs the register operation.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyProperty Register(string name, Type propertyType, Type ownerType) => Register(name, propertyType, ownerType, null);

    /// <summary>Registers a property identity and its metadata.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="propertyType">The propertyType value.</param>
    /// <param name="ownerType">The ownerType value.</param>
    /// <param name="typeMetadata">The typeMetadata value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyProperty Register(string name, Type propertyType, Type ownerType, PropertyMetadata? typeMetadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(propertyType);
        ArgumentNullException.ThrowIfNull(ownerType);
        var metadata = typeMetadata ?? new PropertyMetadata(propertyType.IsValueType ? Activator.CreateInstance(propertyType) : null);
        if (metadata.DefaultValue is not null && !propertyType.IsInstanceOfType(metadata.DefaultValue))
        {
            throw new ArgumentException("The default value does not match the property type.", nameof(typeMetadata));
        }

        return new(name, propertyType, ownerType, metadata);
    }

    /// <summary>Performs the register attached operation.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType) => RegisterAttached(name, propertyType, ownerType, null);

    /// <summary>Registers a property identity and its metadata.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="propertyType">The propertyType value.</param>
    /// <param name="ownerType">The ownerType value.</param>
    /// <param name="defaultMetadata">The defaultMetadata value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType, PropertyMetadata? defaultMetadata) => Register(name, propertyType, ownerType, defaultMetadata);
}
