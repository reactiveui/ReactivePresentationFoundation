// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace RPF.Aot.Generators;

/// <summary>Finds collection constructions retained by stable local variables.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Follows stable local initializers to an exact construction.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="input">The view input.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="boxed">Whether a local initializer boxes the value.</param>
    /// <returns>The original construction when its identity is preserved.</returns>
    private static ExpressionSyntax? FindStableCollectionConstruction(
        SemanticModel model,
        ExpressionSyntax input,
        System.Threading.CancellationToken cancellationToken,
        out bool boxed)
    {
        boxed = false;
        var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var current = UnwrapParentheses(input);
        while (!IsDirectCollectionConstruction(current))
        {
            if (model.GetSymbolInfo(current, cancellationToken).Symbol is not ILocalSymbol local || !visited.Add(local) ||
                !TryGetStableLocalInitializer(model, local, current, cancellationToken, out var initializer))
            {
                return null;
            }

            boxed |= model.GetConversion(initializer!, cancellationToken).IsBoxing;
            current = UnwrapParentheses(initializer!);
        }

        return current;
    }

    /// <summary>Gets a local initializer only when the local cannot be replaced or escape by reference.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="local">The exact local symbol.</param>
    /// <param name="use">The use being followed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="initializer">The identity-preserving initializer.</param>
    /// <returns>Whether the initializer can be followed safely.</returns>
    private static bool TryGetStableLocalInitializer(
        SemanticModel model,
        ILocalSymbol local,
        ExpressionSyntax use,
        System.Threading.CancellationToken cancellationToken,
        out ExpressionSyntax? initializer)
    {
        initializer = null;
        if (local.RefKind != RefKind.None || local.DeclaringSyntaxReferences.Length != 1 ||
            local.DeclaringSyntaxReferences[0].SyntaxTree != model.SyntaxTree ||
            local.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: { } value } declarator ||
            declarator.Parent is not VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax { Parent: BlockSyntax block } statement } ||
            !block.Span.Contains(use.Span) || !PreservesIdentity(model, value, cancellationToken) ||
            !LocalRemainsStable(model, block, statement, local, cancellationToken))
        {
            return false;
        }

        initializer = value;
        return true;
    }

    /// <summary>Checks writes, captures and by-reference escapes throughout the local's remaining scope.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="block">The declaration block.</param>
    /// <param name="statement">The declaration statement.</param>
    /// <param name="local">The exact local symbol.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the local remains stable.</returns>
    private static bool LocalRemainsStable(
        SemanticModel model,
        BlockSyntax block,
        LocalDeclarationStatementSyntax statement,
        ILocalSymbol local,
        System.Threading.CancellationToken cancellationToken)
    {
        var index = block.Statements.IndexOf(statement);
        if (index < 0 || index + 1 >= block.Statements.Count)
        {
            return false;
        }

        var flow = model.AnalyzeDataFlow(block.Statements[index + 1], block.Statements[block.Statements.Count - 1]);
        return flow is { Succeeded: true } && !ContainsLocal(flow.WrittenInside, local) && !ContainsLocal(flow.Captured, local) &&
            !ContainsLocal(flow.UnsafeAddressTaken, local) && !HasByReferenceUse(model, block, local, cancellationToken);
    }

    /// <summary>Compares a flow-analysis set with the exact local.</summary>
    /// <param name="symbols">The symbols in the set.</param>
    /// <param name="local">The local to find.</param>
    /// <returns>Whether the set contains the local.</returns>
    private static bool ContainsLocal(System.Collections.Immutable.ImmutableArray<ISymbol> symbols, ILocalSymbol local)
    {
        foreach (var symbol in symbols)
        {
            if (SymbolEqualityComparer.Default.Equals(symbol, local))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Rejects reference aliases and ref, out or in arguments even when no write is reported.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="block">The declaration block.</param>
    /// <param name="local">The exact local symbol.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether a reference escape was found.</returns>
    private static bool HasByReferenceUse(SemanticModel model, BlockSyntax block, ILocalSymbol local, System.Threading.CancellationToken cancellationToken)
    {
        foreach (var node in block.DescendantNodes())
        {
            if (node is not IdentifierNameSyntax identifier || identifier.Identifier.ValueText != local.Name ||
                !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(identifier, cancellationToken).Symbol, local))
            {
                continue;
            }

            SyntaxNode current = identifier;
            while (current.Parent is ParenthesizedExpressionSyntax)
            {
                current = current.Parent;
            }

            if (current.Parent is RefExpressionSyntax || (current.Parent is ArgumentSyntax argument && IsByReferenceArgument(model, argument, cancellationToken)) ||
                IsByReferenceReceiver(model, current, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Recognizes explicit and implicit by-reference argument passing.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="argument">The argument syntax.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the bound argument can refer to the local storage.</returns>
    private static bool IsByReferenceArgument(SemanticModel model, ArgumentSyntax argument, System.Threading.CancellationToken cancellationToken)
    {
        if (!argument.RefKindKeyword.IsKind(SyntaxKind.None))
        {
            return true;
        }

        var parameter = (model.GetOperation(argument, cancellationToken) as IArgumentOperation)?.Parameter ??
            FindArgumentParameter(model, argument, cancellationToken);
        return parameter is null || parameter.RefKind != RefKind.None;
    }

    /// <summary>Finds a bound parameter when Roslyn does not expose an argument operation.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="argument">The source argument.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matching parameter, or null if the call is not statically bound.</returns>
    private static IParameterSymbol? FindArgumentParameter(SemanticModel model, ArgumentSyntax argument, System.Threading.CancellationToken cancellationToken)
    {
        if (argument.Parent is not BaseArgumentListSyntax list || list.Parent is null)
        {
            return null;
        }

        var parameters = model.GetSymbolInfo(list.Parent, cancellationToken).Symbol switch
        {
            IMethodSymbol method => method.Parameters,
            IPropertySymbol property => property.Parameters,
            _ => default,
        };
        if (parameters.IsDefaultOrEmpty)
        {
            return null;
        }

        if (argument.NameColon is { } name)
        {
            return FindNamedArgumentParameter(parameters, name.Name.Identifier.ValueText);
        }

        var index = list.Arguments.IndexOf(argument);
        return index >= 0 && index < parameters.Length ? parameters[index] : GetParamsParameter(parameters);
    }

    /// <summary>Finds a parameter for a named argument.</summary>
    /// <param name="parameters">The bound parameters.</param>
    /// <param name="name">The argument name.</param>
    /// <returns>The matching parameter, if present.</returns>
    private static IParameterSymbol? FindNamedArgumentParameter(System.Collections.Immutable.ImmutableArray<IParameterSymbol> parameters, string name)
    {
        foreach (var parameter in parameters)
        {
            if (parameter.Name == name)
            {
                return parameter;
            }
        }

        return null;
    }

    /// <summary>Finds the final parameter for an expanded params argument.</summary>
    /// <param name="parameters">The nonempty bound parameters.</param>
    /// <returns>The params parameter, if present.</returns>
    private static IParameterSymbol? GetParamsParameter(System.Collections.Immutable.ImmutableArray<IParameterSymbol> parameters) =>
        parameters[parameters.Length - 1].IsParams ? parameters[parameters.Length - 1] : null;

    /// <summary>Recognizes a local passed as a by-reference extension-method receiver.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="receiver">The local receiver expression.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the extension method receives its receiver by reference.</returns>
    private static bool IsByReferenceReceiver(SemanticModel model, SyntaxNode receiver, System.Threading.CancellationToken cancellationToken) =>
        receiver.Parent is MemberAccessExpressionSyntax member && member.Expression == receiver && member.Parent is InvocationExpressionSyntax invocation &&
        model.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol { ReducedFrom.Parameters.Length: > 0 } method &&
        method.ReducedFrom!.Parameters[0].RefKind != RefKind.None;
}
