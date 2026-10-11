// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;

namespace RPF.Reactive.Generators;

/// <summary>Writes the type parameters and constraints of a generic owner type for its extension blocks.</summary>
internal static class GenericText
{
    /// <summary>The separator between list items.</summary>
    private const string Separator = ", ";

    /// <summary>Writes the type parameter list of a type and the types that contain it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The list, such as <c>&lt;T&gt;</c>, or an empty string.</returns>
    internal static string ParameterList(INamedTypeSymbol type)
    {
        var parameters = AllTypeParameters(type);
        if (parameters.Count == 0)
        {
            return string.Empty;
        }

        var text = new StringBuilder("<");
        for (var index = 0; index < parameters.Count; index++)
        {
            _ = text.Append(index == 0 ? string.Empty : Separator).Append(parameters[index].Name);
        }

        return text.Append('>').ToString();
    }

    /// <summary>Writes the constraint clauses of the type parameters of a type and the types that contain it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The clauses, each starting with a space, or an empty string.</returns>
    internal static string ConstraintClauses(INamedTypeSymbol type)
    {
        var text = new StringBuilder();
        foreach (var parameter in AllTypeParameters(type))
        {
            var constraints = Constraints(parameter);
            if (constraints.Count > 0)
            {
                _ = text.Append(" where ").Append(parameter.Name).Append(" : ").Append(string.Join(Separator, constraints));
            }
        }

        return text.ToString();
    }

    /// <summary>Lists the type parameters of a type, outermost containing type first.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The type parameters.</returns>
    private static List<ITypeParameterSymbol> AllTypeParameters(INamedTypeSymbol type)
    {
        var parameters = type.ContainingType is { } outer ? AllTypeParameters(outer) : [];
        parameters.AddRange(type.TypeParameters);
        return parameters;
    }

    /// <summary>Lists the constraints of a type parameter in the order C# requires.</summary>
    /// <param name="parameter">The type parameter.</param>
    /// <returns>The constraints.</returns>
    private static List<string> Constraints(ITypeParameterSymbol parameter)
    {
        List<string> constraints = [];
        if (parameter.HasUnmanagedTypeConstraint)
        {
            constraints.Add("unmanaged");
        }
        else if (parameter.HasValueTypeConstraint)
        {
            constraints.Add("struct");
        }
        else if (parameter.HasReferenceTypeConstraint)
        {
            constraints.Add("class");
        }
        else if (parameter.HasNotNullConstraint)
        {
            constraints.Add("notnull");
        }

        foreach (var constraint in parameter.ConstraintTypes)
        {
            constraints.Add(constraint.ToDisplayString(ObservableSourceWriter.TypeFormat));
        }

        if (parameter.HasConstructorConstraint)
        {
            constraints.Add("new()");
        }

        return constraints;
    }
}
