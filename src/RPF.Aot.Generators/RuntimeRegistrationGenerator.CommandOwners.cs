// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace RPF.Aot.Generators;

/// <summary>Finds the classes of the consumer that own commands, so that <c>CommandConverter</c> can resolve them without reflection.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Finds a class of the consumer that declares a public static command member.</summary>
    /// <param name="syntax">The candidate class and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The owner and the location of its declaration, or null when the class owns no command.</returns>
    private static StaticMemberOwner? FindCommandOwner(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var declaration = (ClassDeclarationSyntax)syntax.Node;
        if (!TryGetCommandInterface(syntax.SemanticModel.Compilation, out var command) ||
            syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol type ||
            !IsCommandOwnerCandidate(type))
        {
            return null;
        }

        foreach (var member in type.GetMembers())
        {
            if (member.IsStatic && member.DeclaredAccessibility == Accessibility.Public && IsCommandMember(member, command))
            {
                return new(type, declaration.Identifier.GetLocation());
            }
        }

        return null;
    }

    /// <summary>Finds the command interface when the consumer can register static members and is not the framework itself.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="command">Receives the command interface.</param>
    /// <returns>Whether command owners of this compilation are registered.</returns>
    private static bool TryGetCommandInterface(Compilation compilation, out INamedTypeSymbol command)
    {
        command = compilation.GetTypeByMetadataName("System.Windows.Input.ICommand")!;
        var registry = compilation.GetTypeByMetadataName("RPF.XamlStaticMemberRegistry");
        return command is not null && registry is not null && HasStaticMemberRegistration(registry) && !DefinesCommandConverter(compilation);
    }

    /// <summary>Checks whether the compilation is the framework itself, which resolves its own command owners without registration.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the compilation declares <c>CommandConverter</c>.</returns>
    private static bool DefinesCommandConverter(Compilation compilation) =>
        compilation.GetTypeByMetadataName("System.Windows.Input.CommandConverter") is { } converter &&
        SymbolEqualityComparer.Default.Equals(converter.ContainingAssembly, compilation.Assembly);

    /// <summary>Checks the syntax of a class that may declare a public static field or property, without using the semantic model.</summary>
    /// <param name="node">The syntax node.</param>
    /// <returns>Whether the node is a non-generic class with a public static field or property.</returns>
    private static bool IsCommandOwnerSyntax(SyntaxNode node)
    {
        if (node is not ClassDeclarationSyntax { TypeParameterList: null } declaration)
        {
            return false;
        }

        foreach (var member in declaration.Members)
        {
            if ((member is FieldDeclarationSyntax or PropertyDeclarationSyntax) && HasPublicStaticModifiers(member))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that a member declaration is both public and static.</summary>
    /// <param name="member">The member declaration.</param>
    /// <returns>Whether both modifiers are present.</returns>
    private static bool HasPublicStaticModifiers(MemberDeclarationSyntax member)
    {
        var isPublic = false;
        var isStatic = false;
        foreach (var modifier in member.Modifiers)
        {
            isPublic |= modifier.IsKind(SyntaxKind.PublicKeyword);
            isStatic |= modifier.IsKind(SyntaxKind.StaticKeyword);
        }

        return isPublic && isStatic;
    }

    /// <summary>Checks that a class can be named by generated code: it is not generic and it and the classes around it are public or internal.</summary>
    /// <param name="type">The class.</param>
    /// <returns>Whether the generated registration may name it.</returns>
    private static bool IsCommandOwnerCandidate(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity != 0 || current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether a member is a readable field or property that holds a command.</summary>
    /// <param name="member">The member.</param>
    /// <param name="command">The command interface.</param>
    /// <returns>Whether the member is a static command member.</returns>
    private static bool IsCommandMember(ISymbol member, INamedTypeSymbol command) => member switch
    {
        IFieldSymbol { IsConst: false } field => IsCommandType(field.Type, command),
        IPropertySymbol { IsIndexer: false, GetMethod.DeclaredAccessibility: Accessibility.Public } property => IsCommandType(property.Type, command),
        _ => false,
    };

    /// <summary>Checks whether a type is the command interface or implements it.</summary>
    /// <param name="type">The member type.</param>
    /// <param name="command">The command interface.</param>
    /// <returns>Whether values of the type are commands.</returns>
    private static bool IsCommandType(ITypeSymbol type, INamedTypeSymbol command)
    {
        if (SymbolEqualityComparer.Default.Equals(type, command))
        {
            return true;
        }

        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, command))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Joins the owners named by static member assignments and the command owners that the consumer declares.</summary>
    /// <param name="named">The owners that are assigned to a static extension.</param>
    /// <param name="commands">The command owners.</param>
    /// <returns>Both sets.</returns>
    private static ImmutableArray<StaticMemberOwner?> JoinStaticMemberOwners(ImmutableArray<StaticMemberOwner?> named, ImmutableArray<StaticMemberOwner?> commands)
    {
        if (commands.IsDefaultOrEmpty)
        {
            return named;
        }

        return named.IsDefaultOrEmpty ? commands : named.AddRange(commands);
    }
}
