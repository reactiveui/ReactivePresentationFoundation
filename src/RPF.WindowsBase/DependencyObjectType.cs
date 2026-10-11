// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>Identifies a dependency object's CLR type and its dependency-object base types.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "The canonical WPF type is nonsealed and exposes no public or protected constructor.")]
public class DependencyObjectType
{
    /// <summary>Interns descriptors without keeping collectible CLR types alive.</summary>
    private static readonly ConditionalWeakTable<Type, DependencyObjectType> Types = new();

    /// <summary>Serializes descriptor creation and unique identifier assignment.</summary>
    private static readonly Lock TypeGate = new();

    /// <summary>Stores the next unused zero-based identifier.</summary>
    private static int _nextId;

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectType"/> class.</summary>
    /// <param name="systemType">The represented CLR type.</param>
    /// <param name="baseType">The immediate dependency-object base descriptor.</param>
    private DependencyObjectType(Type systemType, DependencyObjectType? baseType)
    {
        SystemType = systemType;
        BaseType = baseType;
        Id = _nextId++;
    }

    /// <summary>Gets the unique zero-based descriptor identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the represented CLR type's name.</summary>
#nullable disable annotations
    public string Name
#nullable restore annotations
        => SystemType.Name;

    /// <summary>Gets the represented CLR type.</summary>
#nullable disable annotations
    public Type SystemType { get; }
#nullable restore annotations

    /// <summary>Gets the immediate dependency-object base descriptor, or null for <see cref="DependencyObject"/>.</summary>
#nullable disable annotations
    public DependencyObjectType BaseType { get; }
#nullable restore annotations

    /// <summary>Gets the interned descriptor for a dependency-object CLR type.</summary>
    /// <param name="systemType">The dependency-object CLR type.</param>
    /// <returns>The type's stable descriptor.</returns>
#nullable disable annotations
    public static DependencyObjectType FromSystemType(Type systemType)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(systemType);
        if (Types.TryGetValue(systemType, out var descriptor))
        {
            return descriptor;
        }

        if (!typeof(DependencyObject).IsAssignableFrom(systemType))
        {
            throw new ArgumentException("The type must derive from DependencyObject.", nameof(systemType));
        }

        lock (TypeGate)
        {
            if (!Types.TryGetValue(systemType, out descriptor))
            {
                var baseType = systemType == typeof(DependencyObject) ? null : FromSystemType(systemType.BaseType!);
                descriptor = new(systemType, baseType);
                Types.Add(systemType, descriptor);
            }
        }

        return descriptor;
    }

    /// <summary>Determines whether the object belongs to this type's inheritance hierarchy.</summary>
    /// <param name="dependencyObject">The object to inspect.</param>
    /// <returns>Whether the object is an instance of this type or a derived type.</returns>
#nullable disable annotations
    public bool IsInstanceOfType(DependencyObject dependencyObject)
#nullable restore annotations
        => SystemType.IsInstanceOfType(dependencyObject);

    /// <summary>Determines whether this type strictly derives from the specified type.</summary>
    /// <param name="dependencyObjectType">The proposed base type.</param>
    /// <returns>Whether this type derives from the specified type.</returns>
#nullable disable annotations
    public bool IsSubclassOf(DependencyObjectType dependencyObjectType)
#nullable restore annotations
        => dependencyObjectType is not null && SystemType.IsSubclassOf(dependencyObjectType.SystemType);

    /// <inheritdoc/>
    public override int GetHashCode() => Id;
}
