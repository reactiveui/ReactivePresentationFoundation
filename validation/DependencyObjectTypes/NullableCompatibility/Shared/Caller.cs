// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyObjectTypesNullableFixture;

/// <summary>Compiles ordinary nullable-enabled WPF calls without suppressions.</summary>
public static class Caller
{
    /// <summary>Returns a base descriptor known to exist for this derived CLR type.</summary>
    /// <returns>The dependency-object base descriptor.</returns>
    public static DependencyObjectType KnownBase() => DependencyObjectType.FromSystemType(typeof(Freezable)).BaseType;

    /// <summary>Forwards the canonical nullable-oblivious CLR-type input.</summary>
    /// <param name="type">The CLR type supplied by the caller.</param>
    /// <returns>The descriptor, if the runtime accepts the supplied type.</returns>
    public static DependencyObjectType ForwardType(Type? type) => DependencyObjectType.FromSystemType(type);

    /// <summary>Checks compilation of a null argument; this method is not executed.</summary>
    /// <returns>No value; runtime validation rejects null.</returns>
    public static DependencyObjectType NullType() => DependencyObjectType.FromSystemType(null);

    /// <summary>Checks compilation of the canonical instance overload's null input without executing it.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>No value; runtime validation rejects null.</returns>
    public static PropertyMetadata NullOwner(DependencyProperty property) => property.GetMetadata(dependencyObject: null);

    /// <summary>Checks compilation of the canonical descriptor overload's null input without executing it.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>No value; runtime validation rejects null.</returns>
    public static PropertyMetadata NullDescriptor(DependencyProperty property) => property.GetMetadata(dependencyObjectType: null);

}
