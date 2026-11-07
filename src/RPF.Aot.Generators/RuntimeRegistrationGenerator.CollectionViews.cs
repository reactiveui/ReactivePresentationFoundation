// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers exact collection types directly supplied to collection views.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Registers discovery of directly constructed collection-view inputs.</summary>
    /// <param name="context">The initialization context.</param>
    private static void InitializeCollectionViewRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var inputs = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindCollectionViewInput).Where(static input => input is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(inputs), static (output, input) =>
            GenerateCollectionViewRegistrations(output, input.Left, input.Right));
    }

    /// <summary>Finds a directly constructed source passed to the actual collection-view constructor.</summary>
    /// <param name="syntax">The construction and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The source and directly constructed initializer item types.</returns>
    private static CollectionViewInput? FindCollectionViewInput(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        if (!TryGetCollectionViewConstructor(syntax, cancellationToken, out var constructor))
        {
            return null;
        }

        var arguments = syntax.Node switch
        {
            ObjectCreationExpressionSyntax creation => creation.ArgumentList?.Arguments,
            ImplicitObjectCreationExpressionSyntax creation => creation.ArgumentList.Arguments,
            _ => null,
        };
        if (arguments is not { Count: 1 })
        {
            return null;
        }

        var expression = UnwrapParentheses(arguments.Value[0].Expression);
        if (!IsDirectCollectionConstruction(expression) ||
            syntax.SemanticModel.GetTypeInfo(expression, cancellationToken).Type is not { } source ||
            syntax.SemanticModel.ClassifyConversion(expression, constructor!.Parameters[0].Type).IsUserDefined)
        {
            return null;
        }

        var items = CollectCollectionViewItems(syntax.SemanticModel, source, expression, cancellationToken);
        return new(new(source, expression.GetLocation()), items);
    }

    /// <summary>Matches the actual framework collection-view constructor.</summary>
    /// <param name="syntax">The construction and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="constructor">The bound constructor.</param>
    /// <returns>Whether the expected constructor was bound.</returns>
    private static bool TryGetCollectionViewConstructor(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken, out IMethodSymbol? constructor)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var view = compilation.GetTypeByMetadataName("System.Windows.Data.ListCollectionView");
        var registry = compilation.GetTypeByMetadataName("RPF.CollectionViewTypeRegistry");
        constructor = syntax.SemanticModel.GetSymbolInfo(syntax.Node, cancellationToken).Symbol as IMethodSymbol;
        return view is not null && registry is not null && constructor is { Parameters.Length: 1 } &&
            SymbolEqualityComparer.Default.Equals(view.ContainingAssembly, registry.ContainingAssembly) &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, view);
    }

    /// <summary>Checks whether an expression constructs its exact runtime type.</summary>
    /// <param name="expression">The expression to inspect.</param>
    /// <returns>Whether the expression is a direct object or array construction.</returns>
    private static bool IsDirectCollectionConstruction(ExpressionSyntax expression) => expression is
        ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax;

    /// <summary>Finds possible generic and directly initialized representative item types.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="source">The exact source type.</param>
    /// <param name="expression">The source construction.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The possible item types.</returns>
    private static ImmutableArray<StaticMemberOwner?> CollectCollectionViewItems(
        SemanticModel model,
        ITypeSymbol source,
        ExpressionSyntax expression,
        System.Threading.CancellationToken cancellationToken)
    {
        var items = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        if (source is INamedTypeSymbol named)
        {
            foreach (var contract in named.AllInterfaces)
            {
                if (contract.MetadataName == "IEnumerable`1" && contract.TypeArguments.Length == 1 &&
                    contract.TypeArguments[0].SpecialType != SpecialType.System_Object)
                {
                    items.Add(new(contract.TypeArguments[0], expression.GetLocation()));
                }
            }
        }
        else if (source is IArrayTypeSymbol { Rank: 1 } array && array.ElementType.SpecialType != SpecialType.System_Object)
        {
            items.Add(new(array.ElementType, expression.GetLocation()));
        }

        AddCollectionInitializerItems(model, expression, items, cancellationToken);
        return items.ToImmutable();
    }

    /// <summary>Adds exact item constructions from a source initializer.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="expression">The source construction.</param>
    /// <param name="items">The item output.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static void AddCollectionInitializerItems(
        SemanticModel model,
        ExpressionSyntax expression,
        ImmutableArray<StaticMemberOwner?>.Builder items,
        System.Threading.CancellationToken cancellationToken)
    {
        var initializer = expression switch
        {
            ObjectCreationExpressionSyntax creation => creation.Initializer,
            ImplicitObjectCreationExpressionSyntax creation => creation.Initializer,
            ArrayCreationExpressionSyntax creation => creation.Initializer,
            ImplicitArrayCreationExpressionSyntax creation => creation.Initializer,
            _ => null,
        };
        if (initializer is null)
        {
            return;
        }

        foreach (var element in initializer.Expressions)
        {
            var item = UnwrapParentheses(element);
            AddCollectionInitializerItem(model, item, items, cancellationToken);
        }
    }

    /// <summary>Adds the possible runtime types after an initializer's implicit conversion.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="item">The item expression.</param>
    /// <param name="items">The item output.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static void AddCollectionInitializerItem(
        SemanticModel model,
        ExpressionSyntax item,
        ImmutableArray<StaticMemberOwner?>.Builder items,
        System.Threading.CancellationToken cancellationToken)
    {
        if (!IsDirectCollectionConstruction(item))
        {
            return;
        }

        var conversion = model.GetConversion(item, cancellationToken);
        var info = model.GetTypeInfo(item, cancellationToken);
        if (conversion.IsUserDefined || info.Type is not { } type)
        {
            return;
        }

        if ((conversion.IsNumeric || conversion.IsNullable) && info.ConvertedType is { } converted)
        {
            type = converted;
        }

        if (type is INamedTypeSymbol nullable && nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            items.Add(new(nullable.TypeArguments[0], item.GetLocation()));
            if (conversion.IsBoxing)
            {
                return;
            }
        }

        items.Add(new(type, item.GetLocation()));
    }

    /// <summary>Emits registrations for exact types that bind correctly from generated code.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="inputs">The discovered view inputs.</param>
    private static void GenerateCollectionViewRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<CollectionViewInput?> inputs)
    {
        var registry = FindCollectionViewRegistry(compilation);
        if (registry is null)
        {
            return;
        }

        var sources = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var items = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var input in inputs)
        {
            if (input is not null)
            {
                sources.Add(input.Source);
                items.AddRange(input.Items);
            }
        }

        if (sources.Count == 0)
        {
            return;
        }

        var resolved = ResolveRegistrationTypes(compilation, [registry]);
        if (resolved.Count != 1 || resolved[0] is not { } actual || !SameRuntimeType(registry, actual))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ExplicitRegistrationRequired,
                sources[0]!.Location,
                registry.ToDisplayString(),
                "RPF.CollectionViewTypeRegistry.RegisterCollectionType(typeof(T))"));
            return;
        }

        var sourceNames = CollectStaticMemberRegistrations(context, compilation, sources.ToImmutable(), "RPF.CollectionViewTypeRegistry.RegisterCollectionType(typeof(T))");
        var itemNames = CollectStaticMemberRegistrations(context, compilation, items.ToImmutable(), "RPF.CollectionViewTypeRegistry.RegisterItemType(typeof(T))");
        if (sourceNames.Count == 0 && itemNames.Count == 0)
        {
            return;
        }

        AppendCollectionViewSource(context, compilation, sourceNames, itemNames);
    }

    /// <summary>Finds a registry exposing the expected registration methods.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The matching registry, if available.</returns>
    private static INamedTypeSymbol? FindCollectionViewRegistry(Compilation compilation)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.CollectionViewTypeRegistry");
        return registry is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } &&
            HasCollectionRegistration(registry, "RegisterCollectionType") && HasCollectionRegistration(registry, "RegisterItemType") ? registry : null;
    }

    /// <summary>Writes the generated registration initializer.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="sourceNames">The source type names.</param>
    /// <param name="itemNames">The item type names.</param>
    private static void AppendCollectionViewSource(in SourceProductionContext context, Compilation compilation, List<string> sourceNames, List<string> itemNames)
    {
        var className = new StringBuilder("RpfGeneratedCollectionViewRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var generated = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        foreach (var name in sourceNames)
        {
            _ = generated.Append("        global::RPF.CollectionViewTypeRegistry.RegisterCollectionType(typeof(").Append(name).Append("));\n");
        }

        foreach (var name in itemNames)
        {
            _ = generated.Append("        global::RPF.CollectionViewTypeRegistry.RegisterItemType(typeof(").Append(name).Append("));\n");
        }

        _ = generated.Append("    }\n}\n");
        context.AddSource("RpfCollectionViewRegistrations.g.cs", SourceText.From(generated.ToString(), Encoding.UTF8));
    }

    /// <summary>Checks a registry method used by generated source.</summary>
    /// <param name="registry">The registry symbol.</param>
    /// <param name="name">The required method name.</param>
    /// <returns>Whether the public static method accepts one type.</returns>
    private static bool HasCollectionRegistration(INamedTypeSymbol registry, string name)
    {
        foreach (var member in registry.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0 } method &&
                method.Parameters.Length == 1 && method.Parameters[0].RefKind == RefKind.None && method.Parameters[0].Type.ToDisplayString() == "System.Type")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A view source and statically known candidate items.</summary>
    /// <param name="source">The exact constructed source.</param>
    /// <param name="items">Potential inferred or representative item types.</param>
    private sealed class CollectionViewInput(StaticMemberOwner source, ImmutableArray<StaticMemberOwner?> items)
    {
        /// <summary>Gets the exact source.</summary>
        internal StaticMemberOwner Source { get; } = source;

        /// <summary>Gets the candidate items.</summary>
        internal ImmutableArray<StaticMemberOwner?> Items { get; } = items;
    }
}
