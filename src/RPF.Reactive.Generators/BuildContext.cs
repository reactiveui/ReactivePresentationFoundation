// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using Microsoft.CodeAnalysis;

namespace RPF.Reactive.Generators;

/// <summary>The well-known symbols of a compilation.</summary>
/// <param name="compilation">The compilation.</param>
/// <param name="dependencyObject">The dependency object type.</param>
/// <param name="dependencyProperty">The dependency property type.</param>
internal sealed class BuildContext(Compilation compilation, INamedTypeSymbol dependencyObject, INamedTypeSymbol dependencyProperty)
{
    /// <summary>Gets the dependency object type.</summary>
    internal INamedTypeSymbol DependencyObject { get; } = dependencyObject;

    /// <summary>Gets the nullable object type, the value type of a property without a typed accessor.</summary>
    internal ITypeSymbol Object { get; } = compilation.ObjectType.WithNullableAnnotation(NullableAnnotation.Annotated);

    /// <summary>Gets whether a type is or derives from <c>DependencyObject</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether the type is a dependency object.</returns>
    internal bool IsDependencyObject(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, DependencyObject))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a field is a public static read-only dependency property field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="suffix">The required name suffix.</param>
    /// <returns>Whether the field identifies a dependency property.</returns>
    internal bool IsPropertyField(IFieldSymbol field, string suffix) =>
        field is { IsStatic: true, IsReadOnly: true, DeclaredAccessibility: Accessibility.Public }
        && field.Name.Length > suffix.Length
        && field.Name.EndsWith(suffix, StringComparison.Ordinal)
        && SymbolEqualityComparer.Default.Equals(field.Type, dependencyProperty);

    /// <summary>Gets the element type an attached property is observed on.</summary>
    /// <param name="type">The parameter type of its get method.</param>
    /// <returns>That type when it is a dependency object, otherwise <c>DependencyObject</c>.</returns>
    internal ITypeSymbol TargetOf(ITypeSymbol type) => type.TypeKind == TypeKind.Class && IsDependencyObject(type) ? type : DependencyObject;
}
