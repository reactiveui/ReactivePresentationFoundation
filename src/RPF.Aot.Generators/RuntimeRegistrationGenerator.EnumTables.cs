// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Aot.Generators;

/// <summary>Writes typed value tables for enum registrations.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The metadata name of the enum registration in WindowsBase.</summary>
    private const string EnumRegistrationMetadataName = "RPF.RuntimeEnumRegistration`1";

    /// <summary>Checks whether the consumer can call the typed enum registration.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether WindowsBase supplies an accessible enum registration with a table overload.</returns>
    private static bool HasEnumRegistration(Compilation compilation)
    {
        if (compilation.GetTypeByMetadataName(EnumRegistrationMetadataName) is not { IsStatic: true, Arity: 1 } registration
            || registration.DeclaredAccessibility != Accessibility.Public
            || !compilation.IsSymbolAccessibleWithin(registration, compilation.Assembly))
        {
            return false;
        }

        foreach (var member in registration.GetMembers("Register"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0, Parameters.Length: 1 })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the typed enum registration of one enum with its value table.</summary>
    /// <param name="source">The generated source builder.</param>
    /// <param name="type">The enum.</param>
    /// <param name="name">The generated enum spelling.</param>
    private static void AppendEnumRegistration(StringBuilder source, INamedTypeSymbol type, string name)
    {
        _ = source.Append("global::RPF.RuntimeEnumRegistration<").Append(name).Append(">.Register(");
        if (TryGetEnumValues(type, out var values))
        {
            _ = source.Append("static () => new ").Append(name).Append(values.Count == 0 ? "[0]" : "[] { ");
            for (var index = 0; index < values.Count; index++)
            {
                _ = source.Append(index == 0 ? string.Empty : ", ").Append(name).Append('.').Append(EnumMemberName(values[index].Name));
            }

            _ = source.Append(values.Count == 0 ? string.Empty : " }");
        }

        _ = source.Append(");\n");
    }

    /// <summary>Lists the members of an enum in the order of <c>Enum.GetValues</c>.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="values">The members sorted by value, when every value is distinct.</param>
    /// <returns>Whether the table is known; an enum with equal values keeps the runtime order, which only the runtime can reproduce.</returns>
    private static bool TryGetEnumValues(INamedTypeSymbol type, out List<IFieldSymbol> values)
    {
        values = [];
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { IsConst: true, HasConstantValue: true } field)
            {
                values.Add(field);
            }
        }

        values.Sort(static (left, right) => CompareEnumValues(left.ConstantValue, right.ConstantValue));
        for (var index = 1; index < values.Count; index++)
        {
            if (CompareEnumValues(values[index - 1].ConstantValue, values[index].ConstantValue) == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two constants of the underlying type of an enum as the runtime sorts them.</summary>
    /// <param name="left">The left constant.</param>
    /// <param name="right">The right constant.</param>
    /// <returns>The comparison.</returns>
    private static int CompareEnumValues(object? left, object? right) => left switch
    {
        sbyte or short or int or long => Convert.ToInt64(left, CultureInfo.InvariantCulture).CompareTo(Convert.ToInt64(right, CultureInfo.InvariantCulture)),
        _ => Convert.ToUInt64(left, CultureInfo.InvariantCulture).CompareTo(Convert.ToUInt64(right, CultureInfo.InvariantCulture)),
    };

    /// <summary>Spells an enum member as an identifier.</summary>
    /// <param name="name">The member name.</param>
    /// <returns>The name, escaped when it is a keyword.</returns>
    private static string EnumMemberName(string name) => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? $"@{name}" : name;
}
