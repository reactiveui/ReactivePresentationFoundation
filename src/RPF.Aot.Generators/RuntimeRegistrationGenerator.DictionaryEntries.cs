// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Finds dictionary entries for proven object-reader roots.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The parameter count of the reader settings overload.</summary>
    private const int ReaderSettingsParameterCount = 2;

    /// <summary>Registers the bounded dictionary-entry discovery pipeline.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeDictionaryEntryRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindDictionaryEntryCandidate)
            .Where(static candidate => candidate is not null)
            .Collect();
        var nested = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindNestedDictionaryEntryCandidate)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates).Combine(nested), static (output, input) =>
            GenerateDictionaryEntryRegistrations(output, input.Left.Left, input.Left.Right.AddRange(input.Right)));
    }

    /// <summary>Finds a dictionary in a constructed reader root's supported initializer chain.</summary>
    /// <param name="syntax">The candidate construction.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entry type when its initializer chain can be established.</returns>
    private static StaticMemberOwner? FindNestedDictionaryEntryCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var contract = FindDictionaryEntryContract(syntax.SemanticModel.Compilation);
        if (contract is null || syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is not IObjectCreationOperation dictionary ||
            dictionary.Type is not INamedTypeSymbol type || !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, contract.Value.Dictionary))
        {
            return null;
        }

        return IsReaderInitializer(dictionary, contract.Value.Reader, contract.Value.Settings, syntax.SemanticModel, cancellationToken)
            ? new(contract.Value.Entry.Construct(type.TypeArguments.ToArray()), dictionary.Syntax.GetLocation())
            : null;
    }

    /// <summary>Checks whether an object belongs to a supported reader-root initializer chain.</summary>
    /// <param name="value">The nested constructed value.</param>
    /// <param name="readerType">The framework reader type.</param>
    /// <param name="settings">The framework settings type.</param>
    /// <param name="model">The semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the initializer is rooted in a supported reader construction.</returns>
    private static bool IsReaderInitializer(IOperation value, INamedTypeSymbol readerType, INamedTypeSymbol settings, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        var nested = false;
        while (FindInitializerOwner(value) is { } owner)
        {
            nested = true;
            value = owner;
        }

        if (!nested)
        {
            return false;
        }

        return (SkipIdentityConversions(value).Parent is IArgumentOperation { Parameter.Ordinal: 0 } argument &&
            argument.Parent is IObjectCreationOperation reader && IsDefaultSchemaReaderConstructor(reader.Constructor, readerType, settings)) ||
            HasStableReaderUse(value, readerType, settings, model, cancellationToken);
    }

    /// <summary>Finds a reader using the same construction through a proven stable local.</summary>
    /// <param name="root">The enclosing root construction.</param>
    /// <param name="readerType">The reader contract.</param>
    /// <param name="settings">The settings contract.</param>
    /// <param name="model">The semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether a supported reader consumes the stable root.</returns>
    private static bool HasStableReaderUse(IOperation root, INamedTypeSymbol readerType, INamedTypeSymbol settings, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        if (root.Syntax.FirstAncestorOrSelf<VariableDeclaratorSyntax>() is not
            { Parent: VariableDeclarationSyntax { Parent: LocalDeclarationStatementSyntax { Parent: BlockSyntax block } } } declarator)
        {
            return false;
        }

        foreach (var node in block.DescendantNodes())
        {
            if (node.SpanStart > declarator.Span.End && node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax &&
                ReaderConsumesRoot(node, root, readerType, settings, model, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a candidate reader consumes the expected stable construction.</summary>
    /// <param name="node">The candidate construction.</param>
    /// <param name="root">The expected root construction.</param>
    /// <param name="readerType">The reader contract.</param>
    /// <param name="settings">The settings contract.</param>
    /// <param name="model">The semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the reader uses the root through a stable local.</returns>
    private static bool ReaderConsumesRoot(
        SyntaxNode node,
        IOperation root,
        INamedTypeSymbol readerType,
        INamedTypeSymbol settings,
        SemanticModel model,
        System.Threading.CancellationToken cancellationToken)
    {
        if (model.GetOperation(node, cancellationToken) is not IObjectCreationOperation reader || !IsDefaultSchemaReaderConstructor(reader.Constructor, readerType, settings))
        {
            return false;
        }

        foreach (var argument in reader.Arguments)
        {
            if (argument.Parameter?.Ordinal == 0 && UnwrapDictionaryArgument(argument.Value) is { } input &&
                FindReaderRootConstruction(model, input, cancellationToken) is { } candidate && candidate.Location.SourceSpan == root.Syntax.Span)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the object constructed by an enclosing property or collection initializer.</summary>
    /// <param name="value">The initialized value.</param>
    /// <returns>The containing construction, or null.</returns>
    private static IObjectCreationOperation? FindInitializerOwner(IOperation value) =>
        FindInitializerConstruction(GetEnclosingInitializer(value));

    /// <summary>Finds the initializer containing the constructed value.</summary>
    /// <param name="value">The constructed value.</param>
    /// <returns>The containing initializer, or null.</returns>
    private static IObjectOrCollectionInitializerOperation? GetEnclosingInitializer(IOperation value) =>
        SkipIdentityConversions(value).Parent switch
        {
            ISimpleAssignmentOperation { Target: IPropertyReferenceOperation, Parent: IObjectOrCollectionInitializerOperation assignment } => assignment,
            IArgumentOperation { Parent: IInvocationOperation { IsImplicit: true, TargetMethod.Name: "Add", Parent: IObjectOrCollectionInitializerOperation collection } } => collection,
            _ => null,
        };

    /// <summary>Walks member initializers to the containing object construction.</summary>
    /// <param name="initializer">The nested initializer, if present.</param>
    /// <returns>The object construction, if any.</returns>
    private static IObjectCreationOperation? FindInitializerConstruction(IObjectOrCollectionInitializerOperation? initializer)
    {
        while (initializer?.Parent is IMemberInitializerOperation { Parent: IObjectOrCollectionInitializerOperation outer })
        {
            initializer = outer;
        }

        return initializer?.Parent as IObjectCreationOperation;
    }

    /// <summary>Skips implicit identity and reference conversions around a constructed value.</summary>
    /// <param name="operation">The constructed value.</param>
    /// <returns>The outermost supported operation.</returns>
    private static IOperation SkipIdentityConversions(IOperation operation)
    {
        while (operation.Parent is IConversionOperation { IsImplicit: true } conversion &&
            IsSupportedInitializerConversion(operation, conversion))
        {
            operation = conversion;
        }

        return operation;
    }

    /// <summary>Accepts identity-preserving conversions, including target-typed object creation.</summary>
    /// <param name="operand">The constructed value.</param>
    /// <param name="conversion">The implicit conversion around it.</param>
    /// <returns>Whether the conversion preserves the constructed runtime type.</returns>
    private static bool IsSupportedInitializerConversion(IOperation operand, IConversionOperation conversion) =>
        conversion.Conversion.IsIdentity || conversion.Conversion.IsReference ||
        (operand is IObjectCreationOperation { Syntax: ImplicitObjectCreationExpressionSyntax } && !conversion.Conversion.IsUserDefined &&
            SymbolEqualityComparer.Default.Equals(operand.Type, conversion.Type));

    /// <summary>Finds an exact BCL dictionary passed to a default-schema reader constructor.</summary>
    /// <param name="syntax">The candidate reader construction.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The exact entry type and source location when statically known.</returns>
    private static StaticMemberOwner? FindDictionaryEntryCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var contract = FindDictionaryEntryContract(syntax.SemanticModel.Compilation);
        if (contract is null ||
            syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is not IObjectCreationOperation creation ||
            !IsDefaultSchemaReaderConstructor(creation.Constructor, contract.Value.Reader, contract.Value.Settings))
        {
            return null;
        }

        foreach (var argument in creation.Arguments)
        {
            if (argument.Parameter?.Ordinal != 0 || UnwrapDictionaryArgument(argument.Value) is not { } input ||
                FindReaderRootConstruction(syntax.SemanticModel, input, cancellationToken) is not { Type: INamedTypeSymbol constructed } root ||
                !SymbolEqualityComparer.Default.Equals(constructed.OriginalDefinition, contract.Value.Dictionary))
            {
                continue;
            }

            return new(contract.Value.Entry.Construct(constructed.TypeArguments.ToArray()), root.Location);
        }

        return null;
    }

    /// <summary>Finds the paired framework contracts and BCL collection types.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The required type symbols, or null when unavailable.</returns>
    private static (INamedTypeSymbol Reader, INamedTypeSymbol Settings, INamedTypeSymbol Dictionary, INamedTypeSymbol Entry)? FindDictionaryEntryContract(Compilation compilation)
    {
        var reader = compilation.GetTypeByMetadataName("System.Xaml.XamlObjectReader");
        var settings = compilation.GetTypeByMetadataName("System.Xaml.XamlObjectReaderSettings");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlDictionaryEntryRegistry");
        var dictionary = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
        var entry = compilation.GetTypeByMetadataName("System.Collections.Generic.KeyValuePair`2");
        if (reader is null || settings is null || registry is null || dictionary is null || entry is null)
        {
            return null;
        }

        return SymbolEqualityComparer.Default.Equals(reader.ContainingAssembly, settings.ContainingAssembly) &&
            IsReaderRegistry(compilation, reader, registry) && IsMetadataType(dictionary) && IsMetadataType(entry)
            ? (reader, settings, dictionary, entry)
            : null;
    }

    /// <summary>Checks the registry paired with the reader assembly.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="reader">The framework reader.</param>
    /// <param name="registry">The candidate registry.</param>
    /// <returns>Whether the registration contract is usable.</returns>
    private static bool IsReaderRegistry(Compilation compilation, INamedTypeSymbol reader, INamedTypeSymbol registry) =>
        SymbolEqualityComparer.Default.Equals(reader.ContainingAssembly, registry.ContainingAssembly) &&
        registry.IsStatic && registry.DeclaredAccessibility == Accessibility.Public &&
        HasBooleanProperty(registry, "ReflectionFallbackEnabled") && HasDictionaryEntryRegistration(compilation, registry);

    /// <summary>Checks the exact public registration signature.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registry">The candidate registry.</param>
    /// <returns>Whether a compatible registration method exists.</returns>
    private static bool HasDictionaryEntryRegistration(Compilation compilation, INamedTypeSymbol registry)
    {
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        foreach (var member in registry.GetMembers("Register"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0, ReturnsVoid: true } method &&
                method.Parameters.Length == 1 && method.Parameters[0].RefKind == RefKind.None &&
                SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, runtimeType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Rejects locally declared lookalikes for BCL collection types.</summary>
    /// <param name="type">The candidate type.</param>
    /// <returns>Whether the type comes from metadata.</returns>
    private static bool IsMetadataType(INamedTypeSymbol type) => !type.Locations.Any(static location => location.IsInSource);

    /// <summary>Checks the one-argument reader and its settings overload.</summary>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="reader">The framework reader type.</param>
    /// <param name="settings">The framework settings type.</param>
    /// <returns>Whether the constructor creates its own schema.</returns>
    private static bool IsDefaultSchemaReaderConstructor(IMethodSymbol? constructor, INamedTypeSymbol reader, INamedTypeSymbol settings) =>
        constructor is { DeclaredAccessibility: Accessibility.Public, IsStatic: false } &&
        SymbolEqualityComparer.Default.Equals(constructor.ContainingType, reader) &&
        constructor.Parameters.Length is 1 or ReaderSettingsParameterCount && constructor.Parameters[0].RefKind == RefKind.None &&
        constructor.Parameters[0].Type.SpecialType == SpecialType.System_Object &&
        (constructor.Parameters.Length == 1 || (constructor.Parameters[1].RefKind == RefKind.None &&
            SymbolEqualityComparer.Default.Equals(constructor.Parameters[1].Type, settings)));

    /// <summary>Removes parentheses and implicit identity or reference conversions only.</summary>
    /// <param name="operation">The constructor argument.</param>
    /// <returns>The direct operation, or null for an unsupported conversion.</returns>
    private static IOperation? UnwrapDictionaryArgument(IOperation operation)
    {
        while (true)
        {
            if (operation is IParenthesizedOperation parenthesized)
            {
                operation = parenthesized.Operand;
            }
            else if (operation is IConversionOperation conversion)
            {
                if (!conversion.IsImplicit || !(conversion.Conversion.IsIdentity || conversion.Conversion.IsReference))
                {
                    return null;
                }

                operation = conversion.Operand;
            }
            else
            {
                return operation;
            }
        }
    }

    /// <summary>Emits exact entry registrations in deterministic order.</summary>
    /// <param name="context">The source output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered entry types.</param>
    private static void GenerateDictionaryEntryRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlDictionaryEntryRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedDictionaryEntryRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlDictionaryEntryRegistry.ReflectionFallbackEnabled)\n        {\n");
        foreach (var registration in registrations)
        {
            _ = source.Append("            global::RPF.XamlDictionaryEntryRegistry.Register(typeof(").Append(registration).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfDictionaryEntryRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }
}
