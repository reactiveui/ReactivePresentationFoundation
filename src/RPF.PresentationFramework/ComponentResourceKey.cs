// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace System.Windows;

#nullable disable annotations

/// <summary>Identifies a resource by a type in its assembly and a resource identifier.</summary>
[TypeConverter(typeof(Markup.ComponentResourceKeyConverter))]
public class ComponentResourceKey : ResourceKey
{
    /// <summary>The type identifying the resource assembly.</summary>
    private Type _typeInTargetAssembly;

    /// <summary>The identifier assigned to the resource.</summary>
    private object _resourceId;

    /// <summary>Whether an identifier, including null, has been assigned.</summary>
    private bool _resourceIdSet;

    /// <summary>Initializes a new instance of the <see cref="ComponentResourceKey"/> class.</summary>
    public ComponentResourceKey()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ComponentResourceKey"/> class with its target type and resource identifier.</summary>
    /// <param name="typeInTargetAssembly">A type in the assembly containing the resource.</param>
    /// <param name="resourceId">The resource identifier.</param>
    /// <exception cref="ArgumentNullException">Either argument is null.</exception>
    public ComponentResourceKey(Type typeInTargetAssembly, object resourceId)
    {
        ArgumentNullException.ThrowIfNull(typeInTargetAssembly);
        ArgumentNullException.ThrowIfNull(resourceId);
        _typeInTargetAssembly = typeInTargetAssembly;
        _resourceId = resourceId;
        _resourceIdSet = true;
    }

    /// <summary>Gets the assembly containing the target type, or null when no type is assigned.</summary>
    public override Assembly Assembly => _typeInTargetAssembly?.Assembly;

    /// <summary>Gets or sets the resource identifier once.</summary>
    /// <exception cref="InvalidOperationException">The identifier has already been assigned.</exception>
    public object ResourceId
    {
        get => _resourceId;
        set
        {
            if (_resourceIdSet)
            {
                throw new InvalidOperationException("Cannot change ResourceId after it has been set.");
            }

            _resourceId = value;
            _resourceIdSet = true;
        }
    }

    /// <summary>Gets or sets the type in the resource's assembly once.</summary>
    /// <exception cref="ArgumentNullException">The assigned value is null.</exception>
    /// <exception cref="InvalidOperationException">The type has already been assigned.</exception>
    public Type TypeInTargetAssembly
    {
        get => _typeInTargetAssembly;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_typeInTargetAssembly is not null)
            {
                throw new InvalidOperationException("Cannot change TypeInTargetAssembly after it has been set.");
            }

            _typeInTargetAssembly = value;
        }
    }

    /// <summary>Compares the target type and resource identifier with another component resource key.</summary>
    /// <param name="o">The object to compare.</param>
    /// <returns>Whether the object identifies the same resource.</returns>
    [SuppressMessage("Style", "SST1318:Parameter names should match base declaration", Justification = "The parameter name matches the canonical WPF public contract.")]
    [SuppressMessage("Style", "CA1725:Parameter names should match base declaration", Justification = "The parameter name matches the canonical WPF public contract.")]
    public override bool Equals(object o) =>
        o is ComponentResourceKey other &&
        (other._typeInTargetAssembly is null ? _typeInTargetAssembly is null : other._typeInTargetAssembly.Equals(_typeInTargetAssembly)) &&
        (other._resourceId is null ? _resourceId is null : other._resourceId.Equals(_resourceId));

    /// <summary>Returns the combined hashes of the target type and resource identifier.</summary>
    /// <returns>The resource key's hash code.</returns>
    [SuppressMessage("Usage", "SST1482:Hash codes must not depend on mutable fields", Justification = "WPF hashes the current values of its assignable type and identifier.")]
    public override int GetHashCode() => (_typeInTargetAssembly?.GetHashCode() ?? 0) ^ (_resourceId?.GetHashCode() ?? 0);

    /// <summary>Describes the target type and resource identifier.</summary>
    /// <returns>A string containing the target type's full name and the identifier.</returns>
    public override string ToString() => $"TargetType={(_typeInTargetAssembly is null ? "null" : _typeInTargetAssembly.FullName)} ID={(_resourceId is null ? "null" : _resourceId.ToString())}";
}
