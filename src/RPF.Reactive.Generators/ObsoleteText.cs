// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Reactive.Generators;

/// <summary>The obsolete state that a generated member copies from the members it uses.</summary>
/// <param name="attribute">The attribute text, or null.</param>
/// <param name="isError">Whether use of the member is an error.</param>
internal sealed class ObsoleteText(string? attribute, bool isError)
{
    /// <summary>The state of members that are not obsolete.</summary>
    internal static readonly ObsoleteText None = new(null, false);

    /// <summary>The name of the obsolete attribute.</summary>
    private const string ObsoleteAttribute = "ObsoleteAttribute";

    /// <summary>The namespace of the obsolete attribute.</summary>
    private const string SystemNamespace = "System";

    /// <summary>The index of the error flag among the attribute arguments.</summary>
    private const int ErrorArgument = 1;

    /// <summary>Gets the attribute text, or null when nothing is obsolete.</summary>
    internal string? Attribute { get; } = attribute;

    /// <summary>Gets whether use of the member is an error, in which case nothing is generated.</summary>
    internal bool IsError { get; } = isError;

    /// <summary>Reads the obsolete state of the members a generated member uses.</summary>
    /// <param name="first">The first member.</param>
    /// <param name="second">The second member, or null.</param>
    /// <param name="third">The third member, or null.</param>
    /// <returns>The obsolete state.</returns>
    internal static ObsoleteText For(ISymbol first, ISymbol? second, ISymbol? third) => Read(first) ?? Read(second) ?? Read(third) ?? None;

    /// <summary>Gets whether an attribute class is <c>System.ObsoleteAttribute</c>, without formatting its name.</summary>
    /// <param name="type">The attribute class, or null.</param>
    /// <returns>Whether it is the obsolete attribute.</returns>
    private static bool IsObsoleteAttribute(INamedTypeSymbol? type) =>
        type is { Name: ObsoleteAttribute, ContainingType: null, ContainingNamespace: { Name: SystemNamespace, ContainingNamespace.IsGlobalNamespace: true } };

    /// <summary>Reads the obsolete state of one member.</summary>
    /// <param name="symbol">The member, or null.</param>
    /// <returns>The state, or null when the member is not obsolete.</returns>
    private static ObsoleteText? Read(ISymbol? symbol)
    {
        if (symbol is null)
        {
            return null;
        }

        foreach (var data in symbol.GetAttributes())
        {
            if (!IsObsoleteAttribute(data.AttributeClass))
            {
                continue;
            }

            var arguments = data.ConstructorArguments;
            var message = arguments.IsEmpty ? null : arguments[0].Value as string;
            var error = arguments.Length > ErrorArgument && arguments[ErrorArgument].Value is true;
            return new(message is null ? "[global::System.Obsolete]" : $"[global::System.Obsolete({SymbolDisplay.FormatLiteral(message, quote: true)})]", error);
        }

        return null;
    }
}
