// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers declaring types for directly constructed XAML object-reader roots.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Registers the reader serialization metadata pipelines.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeReaderSerializationRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        InitializeShouldSerializeRegistrations(context);
        InitializeCollectionMethodRegistrations(context);
        InitializeCollectionSchemaRegistrations(context);
        InitializeSchemaMemberRegistrations(context);
    }

    /// <summary>Registers the reader-root discovery pipeline.</summary>
    /// <param name="context">The initialization context.</param>
    private static void InitializeShouldSerializeRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindShouldSerializeRoot)
            .Where(static candidate => candidate is not null)
            .Collect();
        var nested = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindNestedShouldSerializeOwner)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates).Combine(nested), static (output, input) =>
            GenerateShouldSerializeRegistrations(output, input.Left.Left, input.Left.Right.AddRange(input.Right)));
    }

    /// <summary>Finds a nested initializer owner in a supported reader root.</summary>
    /// <param name="syntax">The candidate construction.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The constructed owner type and location, if supported.</returns>
    private static StaticMemberOwner? FindNestedShouldSerializeOwner(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        FindNestedRegisteredReaderOwner(syntax, "RPF.XamlShouldSerializeRegistry", cancellationToken);

    /// <summary>Finds a nested initializer owner for a paired reader registry.</summary>
    /// <param name="syntax">The candidate construction.</param>
    /// <param name="registryName">The required registry metadata name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The constructed type and location, if supported.</returns>
    private static StaticMemberOwner? FindNestedRegisteredReaderOwner(GeneratorSyntaxContext syntax, string registryName, System.Threading.CancellationToken cancellationToken)
    {
        var contract = FindRegisteredReaderContract(syntax.SemanticModel.Compilation, registryName);
        return contract is not null && syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is IObjectCreationOperation creation &&
            creation.Type is INamedTypeSymbol type && IsReaderInitializer(creation, contract.Value.Reader, contract.Value.Settings, syntax.SemanticModel, cancellationToken)
            ? new(type, creation.Syntax.GetLocation())
            : null;
    }

    /// <summary>Finds a directly constructed root passed to the real default-schema reader.</summary>
    /// <param name="syntax">The candidate construction.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The root type and source location, when known.</returns>
    private static StaticMemberOwner? FindShouldSerializeRoot(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        FindRegisteredReaderRoot(syntax, "RPF.XamlShouldSerializeRegistry", cancellationToken);

    /// <summary>Finds a supported reader root for a paired registry.</summary>
    /// <param name="syntax">The candidate construction.</param>
    /// <param name="registryName">The required registry metadata name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The root type and location, if supported.</returns>
    private static StaticMemberOwner? FindRegisteredReaderRoot(GeneratorSyntaxContext syntax, string registryName, System.Threading.CancellationToken cancellationToken)
    {
        var contract = FindRegisteredReaderContract(syntax.SemanticModel.Compilation, registryName);
        if (contract is null ||
            syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is not IObjectCreationOperation creation ||
            !IsDefaultSchemaReaderConstructor(creation.Constructor, contract.Value.Reader, contract.Value.Settings))
        {
            return null;
        }

        foreach (var argument in creation.Arguments)
        {
            if (argument.Parameter?.Ordinal != 0 || UnwrapDictionaryArgument(argument.Value) is not { } input)
            {
                continue;
            }

            if (FindReaderRootConstruction(syntax.SemanticModel, input, cancellationToken) is { } result)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>Finds a direct construction or a stable local's original construction.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="input">The reader's object argument.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The constructed type and location, when proven.</returns>
    private static StaticMemberOwner? FindReaderRootConstruction(SemanticModel model, IOperation input, System.Threading.CancellationToken cancellationToken)
    {
        if (input is IObjectCreationOperation direct && direct.Type is INamedTypeSymbol directType)
        {
            return new(directType, direct.Syntax.GetLocation());
        }

        return input is ILocalReferenceOperation && input.Syntax is ExpressionSyntax expression &&
            FindStableCollectionConstruction(model, expression, cancellationToken, out _) is { } construction &&
            model.GetOperation(construction, cancellationToken) is IObjectCreationOperation root && root.Type is INamedTypeSymbol type
            ? new(type, construction.GetLocation())
            : null;
    }

    /// <summary>Finds paired reader and registry contracts.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registryName">The required registry metadata name.</param>
    /// <returns>The reader and settings types, when all contracts match.</returns>
    private static (INamedTypeSymbol Reader, INamedTypeSymbol Settings)? FindRegisteredReaderContract(Compilation compilation, string registryName)
    {
        var reader = compilation.GetTypeByMetadataName("System.Xaml.XamlObjectReader");
        var settings = compilation.GetTypeByMetadataName("System.Xaml.XamlObjectReaderSettings");
        var registry = compilation.GetTypeByMetadataName(registryName);
        return reader is not null && settings is not null && registry is not null &&
            SymbolEqualityComparer.Default.Equals(reader.ContainingAssembly, settings.ContainingAssembly) &&
            IsReaderRegistry(compilation, reader, registry) ? (reader, settings) : null;
    }

    /// <summary>Emits registrations for root and base types declaring instance members.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="roots">The directly constructed roots.</param>
    private static void GenerateShouldSerializeRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> roots)
    {
        var owners = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var root in roots)
        {
            if (root?.Type is not INamedTypeSymbol type)
            {
                continue;
            }

            for (var current = type; current is not null; current = current.BaseType)
            {
                if (DeclaresInstanceMember(current))
                {
                    owners.Add(new(current, root.Location));
                }
            }

            if (FindDictionaryEntryType(compilation, type) is { } entry)
            {
                owners.Add(new(entry, root.Location));
            }
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, owners.ToImmutable(), "RPF.XamlShouldSerializeRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedShouldSerializeRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlShouldSerializeRegistry.ReflectionFallbackEnabled)\n        {\n");
        foreach (var registration in registrations)
        {
            _ = source.Append("            global::RPF.XamlShouldSerializeRegistry.Register(typeof(").Append(registration).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfShouldSerializeRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Finds the entry type of an exact BCL dictionary.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The constructed root or nested type.</param>
    /// <returns>The closed dictionary-entry type, if known.</returns>
    private static INamedTypeSymbol? FindDictionaryEntryType(Compilation compilation, INamedTypeSymbol type)
    {
        var dictionary = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
        var entry = compilation.GetTypeByMetadataName("System.Collections.Generic.KeyValuePair`2");
        return dictionary is not null && entry is not null && IsMetadataType(dictionary) && IsMetadataType(entry) &&
            SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, dictionary)
            ? entry.Construct(type.TypeArguments.ToArray())
            : null;
    }

    /// <summary>Checks for a declared instance property or event that may be exposed by the schema.</summary>
    /// <param name="type">The candidate declaring type.</param>
    /// <returns>Whether the type can contribute a member.</returns>
    private static bool DeclaresInstanceMember(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (!member.IsStatic && (member is IPropertySymbol { IsIndexer: false } || member is IEventSymbol))
            {
                return true;
            }
        }

        return false;
    }
}
