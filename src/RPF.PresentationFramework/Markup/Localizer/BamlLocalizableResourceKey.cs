// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Identifies a localizable BAML resource by element identifier, class, and property.</summary>
public class BamlLocalizableResourceKey
{
    /// <summary>Stores the identifier of the element containing the resource.</summary>
    private readonly string _uid;

    /// <summary>Stores the class name containing the resource.</summary>
    private readonly string _className;

    /// <summary>Stores the property name identifying the resource.</summary>
    private readonly string _propertyName;

    /// <summary>Stores the name of the assembly that defines the class.</summary>
    private readonly string _assemblyName;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizableResourceKey"/> class.</summary>
    /// <param name="uid">The unique identifier of the element containing the resource.</param>
    /// <param name="className">The class name containing the resource.</param>
    /// <param name="propertyName">The property name identifying the resource.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public BamlLocalizableResourceKey(string uid, string className, string propertyName)
        : this(uid, className, propertyName, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizableResourceKey"/> class with the assembly that defines the class.</summary>
    /// <param name="uid">The unique identifier of the element containing the resource.</param>
    /// <param name="className">The class name containing the resource.</param>
    /// <param name="propertyName">The property name identifying the resource.</param>
    /// <param name="assemblyName">The name of the assembly that defines the class, or null.</param>
    /// <exception cref="ArgumentNullException">An argument other than the assembly name is null.</exception>
    internal BamlLocalizableResourceKey(string uid, string className, string propertyName, string assemblyName)
    {
        ArgumentNullException.ThrowIfNull(uid);
        ArgumentNullException.ThrowIfNull(className);
        ArgumentNullException.ThrowIfNull(propertyName);
        _uid = uid;
        _className = className;
        _propertyName = propertyName;
        _assemblyName = assemblyName;
    }

    /// <summary>Gets the name of the assembly defining the resource class, when supplied by extraction.</summary>
    public string AssemblyName => _assemblyName;

    /// <summary>Gets the class name containing the resource.</summary>
    public string ClassName => _className;

    /// <summary>Gets the property name identifying the resource.</summary>
    public string PropertyName => _propertyName;

    /// <summary>Gets the unique identifier of the element containing the resource.</summary>
    public string Uid => _uid;

    /// <summary>Determines whether another key identifies the same resource.</summary>
    /// <param name="other">The key to compare.</param>
    /// <returns>Whether the identifier, class, and property match.</returns>
    public bool Equals(BamlLocalizableResourceKey other) => other is not null
        && _uid == other._uid
        && _className == other._className
        && _propertyName == other._propertyName;

    /// <summary>Determines whether an object is a key identifying the same resource.</summary>
    /// <param name="other">The object to compare.</param>
    /// <returns>Whether the object is a key with matching identifier, class, and property.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF override names its parameter other.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "The canonical WPF override names its parameter other.")]
    public override bool Equals(object other) => Equals(other as BamlLocalizableResourceKey);

    /// <summary>Returns a hash code for the identifier, class, and property.</summary>
    /// <returns>The exclusive-or of the three component hash codes.</returns>
    public override int GetHashCode() => _uid.GetHashCode() ^ _className.GetHashCode() ^ _propertyName.GetHashCode();
}

#nullable restore annotations
