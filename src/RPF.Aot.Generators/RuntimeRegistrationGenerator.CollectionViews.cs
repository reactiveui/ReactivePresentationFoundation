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
    /// <summary>The framework default-view method name.</summary>
    private const string DefaultViewMethodName = "GetDefaultView";

    /// <summary>The collection-view metadata registry name.</summary>
    private const string CollectionViewRegistryName = "RPF.CollectionViewTypeRegistry";

    /// <summary>The collection-view source property name.</summary>
    private const string CollectionSourceName = "Source";

    /// <summary>The items-control source property name.</summary>
    private const string ItemsSourceName = "ItemsSource";

    /// <summary>The framework binding context property name.</summary>
    private const string DataContextName = "DataContext";

    /// <summary>Registers discovery of directly constructed collection-view inputs.</summary>
    /// <param name="context">The initialization context.</param>
    private static void InitializeCollectionViewRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var inputs = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax || IsDefaultViewCandidate(node) || IsCollectionSourceCandidate(node),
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
        if (syntax.Node is InvocationExpressionSyntax invocation)
        {
            return FindDefaultViewInput(syntax.SemanticModel, invocation, cancellationToken);
        }

        if (syntax.Node is AssignmentExpressionSyntax assignment)
        {
            return FindCollectionSourceInput(syntax.SemanticModel, assignment, cancellationToken);
        }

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
        return arguments is { Count: 1 }
            ? FindDirectCollectionViewInput(syntax.SemanticModel, arguments.Value[0].Expression, constructor!.Parameters[0].Type, false, cancellationToken)
            : null;
    }

    /// <summary>Finds an exact direct collection and its candidate item types.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="input">The view input expression.</param>
    /// <param name="parameterType">The bound parameter type.</param>
    /// <param name="requireDefaultList">Whether the default-view path must directly use this list.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The input registration candidates.</returns>
    private static CollectionViewInput? FindDirectCollectionViewInput(
        SemanticModel model,
        ExpressionSyntax input,
        ITypeSymbol parameterType,
        bool requireDefaultList,
        System.Threading.CancellationToken cancellationToken)
    {
        var expression = FindStableCollectionConstruction(model, input, cancellationToken, out var boxed);
        if (expression is null || model.GetTypeInfo(expression, cancellationToken).Type is not { } source ||
            model.ClassifyConversion(input, parameterType).IsUserDefined)
        {
            return null;
        }

        source = CollectionRuntimeType(model, expression, source, boxed || model.ClassifyConversion(input, parameterType).IsBoxing, cancellationToken);

        if (requireDefaultList && !IsDirectDefaultList(model.Compilation, source))
        {
            return null;
        }

        var items = CollectCollectionViewItems(model, source, expression, cancellationToken);
        return new(new(source, expression.GetLocation()), items);
    }

    /// <summary>Gets the actual source type after nullable boxing.</summary>
    /// <param name="model">The semantic model.</param>
    /// <param name="expression">The source construction.</param>
    /// <param name="source">The constructed type.</param>
    /// <param name="boxed">Whether a later conversion boxes the value.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The boxed runtime type or the original type.</returns>
    private static ITypeSymbol CollectionRuntimeType(SemanticModel model, ExpressionSyntax expression, ITypeSymbol source, bool boxed, System.Threading.CancellationToken cancellationToken)
    {
        ExpressionSyntax contextualExpression = expression;
        while (contextualExpression.Parent is ParenthesizedExpressionSyntax parenthesized)
        {
            contextualExpression = parenthesized;
        }

        return (boxed || model.GetConversion(contextualExpression, cancellationToken).IsBoxing) &&
            source is INamedTypeSymbol nullable && nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T ? nullable.TypeArguments[0] : source;
    }

    /// <summary>Recognizes calls that could request the framework default view.</summary>
    /// <param name="node">The syntax node.</param>
    /// <returns>Whether semantic inspection is warranted.</returns>
    private static bool IsDefaultViewCandidate(SyntaxNode node) => node is InvocationExpressionSyntax
    {
        Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: DefaultViewMethodName } or IdentifierNameSyntax { Identifier.ValueText: DefaultViewMethodName },
    };

    /// <summary>Finds a directly constructed source of the actual framework default-view method.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="invocation">The invocation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The input registration candidates.</returns>
    private static CollectionViewInput? FindDefaultViewInput(SemanticModel model, InvocationExpressionSyntax invocation, System.Threading.CancellationToken cancellationToken)
    {
        var viewSource = model.Compilation.GetTypeByMetadataName("System.Windows.Data.CollectionViewSource");
        var registry = model.Compilation.GetTypeByMetadataName(CollectionViewRegistryName);
        return viewSource is not null && registry is not null && invocation.ArgumentList.Arguments.Count == 1 &&
            SymbolEqualityComparer.Default.Equals(viewSource.ContainingAssembly, registry.ContainingAssembly) &&
            model.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol { IsStatic: true, Name: DefaultViewMethodName, Parameters.Length: 1 } method &&
            SymbolEqualityComparer.Default.Equals(method.ContainingType, viewSource)
            ? FindDirectCollectionViewInput(model, invocation.ArgumentList.Arguments[0].Expression, method.Parameters[0].Type, true, cancellationToken)
            : null;
    }

    /// <summary>Recognizes source assignments for semantic inspection.</summary>
    /// <param name="node">The syntax node.</param>
    /// <returns>Whether the assignment names a collection source.</returns>
    private static bool IsCollectionSourceCandidate(SyntaxNode node) => node is AssignmentExpressionSyntax
    {
        Left: MemberAccessExpressionSyntax { Name.Identifier.ValueText: CollectionSourceName or ItemsSourceName or DataContextName } or
            IdentifierNameSyntax { Identifier.ValueText: CollectionSourceName or ItemsSourceName or DataContextName },
    };

    /// <summary>Finds a direct assignment to a framework collection-source property.</summary>
    /// <param name="model">The source semantic model.</param>
    /// <param name="assignment">The source assignment.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The input registration candidates.</returns>
    private static CollectionViewInput? FindCollectionSourceInput(SemanticModel model, AssignmentExpressionSyntax assignment, System.Threading.CancellationToken cancellationToken)
    {
        var registry = model.Compilation.GetTypeByMetadataName(CollectionViewRegistryName);
        return registry is not null && model.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is IPropertySymbol property &&
            SymbolEqualityComparer.Default.Equals(property.ContainingAssembly, registry.ContainingAssembly) && IsFrameworkCollectionSource(model.Compilation, property)
            ? FindDirectCollectionViewInput(model, assignment.Right, property.Type, true, cancellationToken)
            : null;
    }

    /// <summary>Matches the actual framework source properties, including inherited uses.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="property">The assigned property.</param>
    /// <returns>Whether this is a supported framework property.</returns>
    private static bool IsFrameworkCollectionSource(Compilation compilation, IPropertySymbol property) =>
        (property.Name == CollectionSourceName && SymbolEqualityComparer.Default.Equals(property.ContainingType, compilation.GetTypeByMetadataName("System.Windows.Data.CollectionViewSource"))) ||
        (property.Name == ItemsSourceName && SymbolEqualityComparer.Default.Equals(property.ContainingType, compilation.GetTypeByMetadataName("System.Windows.Controls.ItemsControl"))) ||
        IsKnownProperty(compilation, property, CollectionSourceName, "System.Windows.Data.Binding") ||
        IsKnownProperty(compilation, property, DataContextName, "System.Windows.FrameworkElement") ||
        IsKnownProperty(compilation, property, DataContextName, "System.Windows.FrameworkContentElement");

    /// <summary>Checks whether default-view creation uses this exact list rather than a custom view or list source.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The constructed source type.</param>
    /// <returns>Whether it is an ordinary list source.</returns>
    private static bool IsDirectDefaultList(Compilation compilation, ITypeSymbol source)
    {
        if (source is IArrayTypeSymbol)
        {
            return true;
        }

        if (source is not INamedTypeSymbol named)
        {
            return false;
        }

        var list = compilation.GetTypeByMetadataName("System.Collections.IList");
        var listSource = compilation.GetTypeByMetadataName("System.ComponentModel.IListSource");
        var view = compilation.GetTypeByMetadataName("System.ComponentModel.ICollectionView");
        var factory = compilation.GetTypeByMetadataName("System.ComponentModel.ICollectionViewFactory");
        var isList = false;
        foreach (var contract in named.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(contract, listSource) || SymbolEqualityComparer.Default.Equals(contract, view) ||
                SymbolEqualityComparer.Default.Equals(contract, factory))
            {
                return false;
            }

            isList |= SymbolEqualityComparer.Default.Equals(contract, list);
        }

        return isList;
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
        var registry = compilation.GetTypeByMetadataName(CollectionViewRegistryName);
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

    /// <summary>Adds exact item constructions and non-null constants from a source initializer.</summary>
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
        var isConstruction = IsDirectCollectionConstruction(item);
        if (!isConstruction && model.GetConstantValue(item, cancellationToken) is not { HasValue: true, Value: not null })
        {
            return;
        }

        var conversion = model.GetConversion(item, cancellationToken);
        var type = GetCollectionInitializerItemType(model.GetTypeInfo(item, cancellationToken), conversion);
        if (type is null)
        {
            return;
        }

        if (type is INamedTypeSymbol nullable && nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            items.Add(new(nullable.TypeArguments[0], item.GetLocation()));
            if (conversion.IsBoxing || !isConstruction)
            {
                return;
            }
        }

        items.Add(new(type, item.GetLocation()));
    }

    /// <summary>Resolves the known runtime type across built-in initializer conversions.</summary>
    /// <param name="info">The initializer's source and converted types.</param>
    /// <param name="conversion">The implicit conversion into the collection.</param>
    /// <returns>The known item type, or null for dynamic or user-defined conversions.</returns>
    private static ITypeSymbol? GetCollectionInitializerItemType(in TypeInfo info, Conversion conversion)
    {
        if (conversion.IsUserDefined || info.Type is not { TypeKind: not TypeKind.Dynamic } type || info.ConvertedType?.TypeKind == TypeKind.Dynamic)
        {
            return null;
        }

        return (conversion.IsNumeric || conversion.IsNullable || conversion.IsConstantExpression || conversion.IsEnumeration) &&
            info.ConvertedType is { } converted ? converted : type;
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
        var registry = compilation.GetTypeByMetadataName(CollectionViewRegistryName);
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
