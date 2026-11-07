// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Preserves discoverable owner initialization and converter metadata without eagerly initializing owners.</summary>
[Generator(LanguageNames.CSharp)]
public sealed partial class RuntimeRegistrationGenerator : IIncrementalGenerator
{
    /// <summary>The number of arguments in a dictionary add method.</summary>
    private const int DictionaryArity = 2;

    /// <summary>Explains why a type needs registration from an accessible scope.</summary>
    private static readonly DiagnosticDescriptor ExplicitRegistrationRequired = new(
        "RPFAOT001",
        "Explicit Native AOT registration required",
        "Type '{0}' cannot be registered from generated assembly code; use a named accessible closed type or register it explicitly with {1} before Native AOT lookup",
        "NativeAOT",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    /// <summary>Explains why a stack-only type cannot participate in object-based TypeDescriptor conversion.</summary>
    private static readonly DiagnosticDescriptor RefLikeConversionUnsupported = new(
        "RPFAOT002",
        "Ref-like conversion target is unsupported",
        "Ref-like type '{0}' cannot be boxed for TypeDescriptor conversion and was not registered; use an application conversion wrapper that can be boxed",
        "NativeAOT",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    /// <summary>Explains why automatic enum serializer discovery is limited under Native AOT.</summary>
    private static readonly DiagnosticDescriptor EnumSerializerAotUnsupported = new(
        "RPFAOT003",
        "Enum serializer registration requires dynamic code",
        "Automatic registered-only serializer discovery for enum '{0}' is available only when dynamic code is supported; Native AOT enum registration remains unsupported",
        "NativeAOT",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    /// <summary>Explains why a type cannot be a generic array registration argument.</summary>
    private static readonly DiagnosticDescriptor ArrayElementRegistrationUnsupported = new(
        "RPFAOT004",
        "Array element registration is unsupported",
        "Type '{0}' cannot be used as a generic array registration argument; the type may not be a supported array element",
        "NativeAOT",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax,
            static (syntax, cancellationToken) => syntax.Node switch
            {
                BaseTypeDeclarationSyntax declaration => syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken),
                DelegateDeclarationSyntax declaration => syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken),
                _ => null,
            })
            .Where(static type => type is not null)
            .Collect();
        var bindingSources = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is AssignmentExpressionSyntax ||
                (node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } &&
                 member.Name.Identifier.ValueText is "SetBinding" or "SetTemplateBinding"),
            FindBindingCandidate)
            .Where(static type => type is not null)
            .Collect();
        var staticOwners = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is AssignmentExpressionSyntax,
            FindStaticMemberOwner)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(staticOwners), static (output, input) =>
            GenerateStaticMemberRegistrations(output, input.Left, input.Right));
        var arrays = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node switch
            {
                AssignmentExpressionSyntax assignment => UnwrapParentheses(assignment.Right) is TypeOfExpressionSyntax,
                ObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 1 } creation => IsPotentialArrayArgument(creation.ArgumentList.Arguments[0].Expression),
                ImplicitObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 1 } creation => IsPotentialArrayArgument(creation.ArgumentList.Arguments[0].Expression),
                ConstructorInitializerSyntax { ArgumentList.Arguments.Count: 1 } initializer => IsPotentialArrayArgument(initializer.ArgumentList.Arguments[0].Expression),
                _ => false,
            },
            FindArrayElement)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(arrays), static (output, input) =>
            GenerateArrayRegistrations(output, input.Left, input.Right));
        InitializeFactoryTypeRegistrations(context);
        InitializeTextSplitTypeRegistrations(context, types);
        InitializeCollectionViewRegistrations(context);
        InitializeXamlConverterRegistrations(context);
        InitializeSchemaTypeRegistrations(context);
        InitializeDictionaryEntryRegistrations(context);
        InitializeReaderSerializationRegistrations(context);
        var serializers = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is AttributeSyntax or InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "GetSerializerFor" } or IdentifierNameSyntax { Identifier.ValueText: "GetSerializerFor" },
            },
            FindValueSerializerCandidate)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(types).Combine(bindingSources).Combine(serializers), static (output, input) =>
            Generate(output, input.Left.Left.Left, input.Left.Left.Right, input.Left.Right, input.Right));
        context.RegisterSourceOutput(context.CompilationProvider.Combine(serializers), static (output, input) =>
            GenerateValueSerializerRegistrations(output, input.Left, input.Right));
    }

    /// <summary>Finds directly constructed binding sources and named binding targets.</summary>
    /// <param name="syntax">The candidate and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The constructed runtime type when it can be determined.</returns>
    private static BindingSourceCandidate? FindBindingCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        syntax.Node is AssignmentExpressionSyntax ? FindBindingSource(syntax, cancellationToken) : FindNamedBindingTarget(syntax, cancellationToken);

    /// <summary>Finds a constructed receiver or local initializer used by an RPF named binding call.</summary>
    /// <param name="syntax">The invocation and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>A constructed type, or null when no construction can be identified.</returns>
    private static BindingSourceCandidate? FindNamedBindingTarget(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)syntax.Node;
        if (invocation.Expression is not MemberAccessExpressionSyntax member ||
            syntax.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method ||
            !IsNamedBindingMethod(method, syntax.SemanticModel.Compilation))
        {
            return null;
        }

        var construction = FindTargetConstruction(member.Expression, syntax.SemanticModel, cancellationToken);
        if (construction is null)
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(construction, cancellationToken).Type;
        return type is null ? null : new(type, construction.GetLocation(), ImmutableArray<(ITypeSymbol, Location)>.Empty);
    }

    /// <summary>Finds a direct construction or the direct initializer of a named local receiver.</summary>
    /// <param name="receiver">The binding receiver.</param>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The construction expression, if known.</returns>
    private static ExpressionSyntax? FindTargetConstruction(ExpressionSyntax receiver, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        receiver = UnwrapParentheses(receiver);
        if (IsDirectCreation(receiver))
        {
            return receiver;
        }

        if (model.GetSymbolInfo(receiver, cancellationToken).Symbol is not ILocalSymbol local ||
            local.DeclaringSyntaxReferences.FirstOrDefault() is not { } reference || reference.SyntaxTree != model.SyntaxTree ||
            reference.GetSyntax(cancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: { } initializer })
        {
            return null;
        }

        var construction = UnwrapParentheses(initializer);
        return IsDirectCreation(construction) ? construction : null;
    }

    /// <summary>Removes parentheses without changing the value expression.</summary>
    /// <param name="expression">The original expression.</param>
    /// <returns>The unwrapped expression.</returns>
    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    /// <summary>Checks that a method is the framework's named-target binding overload.</summary>
    /// <param name="method">The resolved method.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the method is a named binding overload.</returns>
    private static bool IsNamedBindingMethod(IMethodSymbol method, Compilation compilation) =>
        method.Name is "SetBinding" or "SetTemplateBinding" && !method.Parameters.IsEmpty &&
        method.Parameters[0].Type.SpecialType == SpecialType.System_String &&
        SymbolEqualityComparer.Default.Equals(method.ContainingType, compilation.GetTypeByMetadataName("System.Windows.FrameworkElement"));

    /// <summary>Finds an exact type directly constructed for a binding source or data context.</summary>
    /// <param name="syntax">The candidate assignment and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The constructed type, or null for an indirect or unrelated assignment.</returns>
    private static BindingSourceCandidate? FindBindingSource(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var assignment = (AssignmentExpressionSyntax)syntax.Node;
        var expression = assignment.Right;
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        if (!IsDirectCreation(expression) || !IsSourceAssignment(syntax, assignment, cancellationToken))
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(expression, cancellationToken).Type;
        return type is null ? null : new(type, expression.GetLocation(), FindConstructedItems(syntax.SemanticModel, expression, cancellationToken));
    }

    /// <summary>Finds directly constructed initializer items whose conversion preserves runtime identity.</summary>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="expression">The directly constructed source.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>Exact item type candidates and their construction locations.</returns>
    private static ImmutableArray<(ITypeSymbol Type, Location Location)> FindConstructedItems(SemanticModel model, ExpressionSyntax expression, System.Threading.CancellationToken cancellationToken)
    {
        var initializer = expression switch
        {
            ObjectCreationExpressionSyntax creation => creation.Initializer,
            ImplicitObjectCreationExpressionSyntax creation => creation.Initializer,
            ArrayCreationExpressionSyntax creation => creation.Initializer,
            ImplicitArrayCreationExpressionSyntax creation => creation.Initializer,
            _ => null,
        };
        if (initializer is null || (!initializer.IsKind(SyntaxKind.CollectionInitializerExpression) && !initializer.IsKind(SyntaxKind.ArrayInitializerExpression)))
        {
            return ImmutableArray<(ITypeSymbol, Location)>.Empty;
        }

        var items = ImmutableArray.CreateBuilder<(ITypeSymbol, Location)>();
        foreach (var original in initializer.Expressions)
        {
            var item = original;
            while (item is ParenthesizedExpressionSyntax parenthesized)
            {
                item = parenthesized.Expression;
            }

            if (!IsDirectCreation(item))
            {
                continue;
            }

            if (PreservesIdentity(model, original, cancellationToken) && model.GetTypeInfo(item, cancellationToken).Type is { } itemType)
            {
                items.Add((itemType, item.GetLocation()));
            }
        }

        return items.ToImmutable();
    }

    /// <summary>Checks whether an initializer conversion preserves the constructed value's runtime identity.</summary>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="expression">The initializer expression.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>Whether the conversion preserves identity.</returns>
    private static bool PreservesIdentity(SemanticModel model, ExpressionSyntax expression, System.Threading.CancellationToken cancellationToken)
    {
        var conversion = model.GetConversion(expression, cancellationToken);
        return !conversion.IsUserDefined && (conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing);
    }

    /// <summary>Checks the syntactic forms whose constructed runtime type is known.</summary>
    /// <param name="expression">The source expression.</param>
    /// <returns>Whether it directly constructs an object or array.</returns>
    private static bool IsDirectCreation(ExpressionSyntax expression) =>
        expression is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax;

    /// <summary>Checks the semantic identity of a binding source or data-context assignment.</summary>
    /// <param name="syntax">The candidate and semantic model.</param>
    /// <param name="assignment">The assignment.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>Whether the assigned property supplies a binding source.</returns>
    private static bool IsSourceAssignment(GeneratorSyntaxContext syntax, AssignmentExpressionSyntax assignment, System.Threading.CancellationToken cancellationToken)
    {
        var property = syntax.SemanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol as IPropertySymbol;
        var compilation = syntax.SemanticModel.Compilation;
        return IsKnownProperty(compilation, property, "Source", "System.Windows.Data.Binding") ||
            IsKnownProperty(compilation, property, "DataContext", "System.Windows.FrameworkElement") ||
            IsKnownProperty(compilation, property, "DataContext", "System.Windows.FrameworkContentElement");
    }

    /// <summary>Compares one property to its exact framework declaring type.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="property">The resolved property.</param>
    /// <param name="name">The framework property name.</param>
    /// <param name="ownerName">The framework owner's metadata name.</param>
    /// <returns>Whether the property is the requested framework property.</returns>
    private static bool IsKnownProperty(Compilation compilation, IPropertySymbol? property, string name, string ownerName) =>
        property?.Name == name && SymbolEqualityComparer.Default.Equals(property.ContainingType, compilation.GetTypeByMetadataName(ownerName));

    /// <summary>Collects exact owner types and emits an assembly-local module initializer.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="sourceTypes">The declared source symbols.</param>
    /// <param name="bindingSources">The directly constructed binding source types.</param>
    /// <param name="serializerCandidates">Direct serializer calls and declarations.</param>
    private static void Generate(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<INamedTypeSymbol?> sourceTypes,
        ImmutableArray<BindingSourceCandidate?> bindingSources,
        ImmutableArray<ValueSerializerCandidate?> serializerCandidates)
    {
        if (compilation.GetTypeByMetadataName("RPF.RuntimeTypeRegistry") is null)
        {
            return;
        }

        var owners = new Dictionary<INamedTypeSymbol, Location>(SymbolEqualityComparer.Default);
        var converters = new Dictionary<INamedTypeSymbol, Location>(SymbolEqualityComparer.Default);
        var visitedCollections = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var type in sourceTypes)
        {
            if (type is null || type.TypeKind == TypeKind.Delegate)
            {
                continue;
            }

            var location = type.Locations.FirstOrDefault(static item => item.IsInSource);
            if (location is null)
            {
                continue;
            }

            var typeOwners = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            var typeConverters = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            CollectType(type, typeOwners, typeConverters, visitedCollections, compilation);
            AddCandidates(owners, typeOwners, location);
            AddCandidates(converters, typeConverters, location);
        }

        var enumConverters = new Dictionary<INamedTypeSymbol, Location>(SymbolEqualityComparer.Default);
        CollectSerializerRuntimeConverters(context, compilation, serializerCandidates, converters, enumConverters);
        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class RpfGeneratedRuntimeRegistrations\n{\n"
            + "    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        AppendRegistrations(context, compilation, source, owners, initializer: true);
        AppendPropertyOwnerMethods(context, compilation, source, owners);
        _ = source.Append("        if (!global::RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)\n        {\n");
        AppendRegistrations(context, compilation, source, converters, initializer: false);
        AppendDynamicEnumRuntimeConverters(context, compilation, source, enumConverters);
        AppendBindingSources(context, compilation, source, bindingSources);
        AppendPresentationTypeNames(compilation, source, sourceTypes);
        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfRuntimeRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Retains nameable types in presentation XML namespace mappings.</summary>
    /// <param name="compilation">The assembly being compiled.</param>
    /// <param name="source">The generated registrations.</param>
    /// <param name="types">The declared source types.</param>
    private static void AppendPresentationTypeNames(Compilation compilation, StringBuilder source, ImmutableArray<INamedTypeSymbol?> types)
    {
        var namespaces = GetPresentationNamespaces(compilation);
        var names = new SortedDictionary<string, (string Expression, bool VerifyModule)>(StringComparer.Ordinal);
        foreach (var type in types)
        {
            if (type is null || !TryGetPresentationName(compilation, namespaces, type, out var name, out var registration))
            {
                continue;
            }

            names[name] = registration;
        }

        AppendTypeNameRegistrations(source, names.Values);
    }

    /// <summary>Builds a safe registration expression for one mapped declaration.</summary>
    /// <param name="compilation">The assembly being compiled.</param>
    /// <param name="namespaces">The mapped namespaces.</param>
    /// <param name="type">The declared type.</param>
    /// <param name="name">The deterministic generated type spelling.</param>
    /// <param name="registration">The registration expression and identity-check requirement.</param>
    /// <returns>Whether the declaration can be registered.</returns>
    private static bool TryGetPresentationName(
        Compilation compilation,
        HashSet<string> namespaces,
        INamedTypeSymbol type,
        out string name,
        out (string Expression, bool VerifyModule) registration)
    {
        name = RuntimeTypeName(type);
        registration = default;
        var clrNamespace = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();
        if (!namespaces.Contains(clrNamespace) || !CanRegisterPresentationName(type))
        {
            return false;
        }

        var nameOnly = !AccessibleClosedType(compilation, type) || RequiresNameOnlyReference(type);
        var location = type.Locations.FirstOrDefault(static item => item.IsInSource);
        if (!nameOnly && (location is null || ResolveSourceType(compilation, name, location) is not { } resolved || !SameRuntimeType(type, resolved)))
        {
            return false;
        }

        var expression = nameOnly
            ? $"global::System.Type.GetType({SymbolDisplay.FormatLiteral(RuntimeMetadataName(type), true)}, throwOnError: true)!"
            : $"typeof({name})";
        registration = (expression, nameOnly);
        return true;
    }

    /// <summary>Checks whether a mapped declaration has a stable closed runtime name.</summary>
    /// <param name="type">The declared type.</param>
    /// <returns>Whether its metadata name can be registered.</returns>
    private static bool CanRegisterPresentationName(INamedTypeSymbol type)
    {
        if (type.IsFileLocal || type.IsUnboundGenericType)
        {
            return false;
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal || current.TypeArguments.Any(ContainsTypeParameter))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes name registrations and verifies same-module literal lookups.</summary>
    /// <param name="source">The generated source builder.</param>
    /// <param name="registrations">The deterministic registration expressions.</param>
    private static void AppendTypeNameRegistrations(StringBuilder source, IEnumerable<(string Expression, bool VerifyModule)> registrations)
    {
        var index = 0;
        foreach (var (expression, verifyModule) in registrations)
        {
            if (!verifyModule)
            {
                _ = source.Append("            global::RPF.RuntimeTypeRegistry.RegisterTypeName(").Append(expression).Append(");\n");
                continue;
            }

            var variable = $"rpfMappedType{index}";
            index++;
            _ = source.Append("            var ").Append(variable).Append(" = ").Append(expression).Append(";\n")
                .Append("            if (").Append(variable).Append(".Assembly != global::System.Reflection.Assembly.GetExecutingAssembly())\n")
                .Append("                throw new global::System.InvalidOperationException(\"Mapped type resolved outside its declaring assembly.\");\n")
                .Append("            global::RPF.RuntimeTypeRegistry.RegisterTypeName(").Append(variable).Append(");\n");
        }
    }

    /// <summary>Checks whether source references would emit obsolete or experimental diagnostics.</summary>
    /// <param name="type">The type to register.</param>
    /// <returns>Whether registration should use its literal metadata name.</returns>
    private static bool RequiresNameOnlyReference(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() is "System.ObsoleteAttribute" or "System.Diagnostics.CodeAnalysis.ExperimentalAttribute")
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Builds the runtime metadata name for a closed declared type.</summary>
    /// <param name="type">The declared type.</param>
    /// <returns>The namespace-qualified name with nested-type separators.</returns>
    private static string RuntimeMetadataName(INamedTypeSymbol type)
    {
        var names = new Stack<string>();
        for (var current = type; current is not null; current = current.ContainingType)
        {
            names.Push(current.MetadataName);
        }

        var name = string.Join("+", names);
        return type.ContainingNamespace.IsGlobalNamespace ? name : $"{type.ContainingNamespace.ToDisplayString()}.{name}";
    }

    /// <summary>Collects the assembly's mapped presentation CLR namespaces.</summary>
    /// <param name="compilation">The assembly being compiled.</param>
    /// <returns>The distinct mapped namespaces.</returns>
    private static HashSet<string> GetPresentationNamespaces(Compilation compilation)
    {
        const string presentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var namespaces = new HashSet<string>(StringComparer.Ordinal);
        var attributeType = compilation.GetTypeByMetadataName("System.Windows.Markup.XmlnsDefinitionAttribute");
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (attributeType is not null && SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType) &&
                attribute.ConstructorArguments.Length == 2 &&
                attribute.ConstructorArguments[0].Value is string xmlNamespace && xmlNamespace == presentationNamespace &&
                attribute.ConstructorArguments[1].Value is string clrNamespace)
            {
                _ = namespaces.Add(clrNamespace);
            }
        }

        return namespaces;
    }

    /// <summary>Records the source declaration that caused each registration to be discovered.</summary>
    /// <param name="destinations">The accumulated candidates and their use sites.</param>
    /// <param name="candidates">Candidates discovered from one declaration.</param>
    /// <param name="location">The consumer declaration location.</param>
    private static void AddCandidates(Dictionary<INamedTypeSymbol, Location> destinations, HashSet<INamedTypeSymbol> candidates, Location location)
    {
        foreach (var candidate in candidates)
        {
            if (!destinations.ContainsKey(candidate))
            {
                destinations.Add(candidate, location);
            }
        }
    }

    /// <summary>Writes distinct binding source registrations in deterministic order.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="types">Directly constructed source types.</param>
    private static void AppendBindingSources(in SourceProductionContext context, Compilation compilation, StringBuilder source, ImmutableArray<BindingSourceCandidate?> types)
    {
        var unique = new Dictionary<ITypeSymbol, string>(SymbolEqualityComparer.Default);
        foreach (var candidate in types)
        {
            if (candidate is null)
            {
                continue;
            }

            AddBindingSource(context, compilation, unique, candidate.Type, candidate.Location);
            foreach (var element in CollectionElementTypes(compilation, candidate.Type))
            {
                AddBindingSource(context, compilation, unique, element, candidate.Location);
            }

            foreach (var item in candidate.Items)
            {
                AddBindingSource(context, compilation, unique, item.Type, item.Location);
            }
        }

        var ordered = new List<string>(unique.Values);
        ordered.Sort(StringComparer.Ordinal);
        foreach (var registration in ordered)
        {
            _ = source.Append("            global::RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(").Append(registration).Append("));\n");
        }
    }

    /// <summary>Adds a nameable exact type or reports its need for explicit registration.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="unique">The distinct registrations accumulated so far.</param>
    /// <param name="type">The constructed source or declared element type.</param>
    /// <param name="location">The originating assignment location.</param>
    private static void AddBindingSource(in SourceProductionContext context, Compilation compilation, Dictionary<ITypeSymbol, string> unique, ITypeSymbol type, Location location)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        var name = RuntimeTypeName(type);
        var resolved = AccessibleBindingSource(compilation, type) ? ResolveSourceType(compilation, name, location) : null;
        if (resolved is null || !SameRuntimeType(type, resolved))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ExplicitRegistrationRequired,
                location,
                type.ToDisplayString(),
                "RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))"));
            return;
        }

        if (unique.ContainsKey(resolved))
        {
            return;
        }

        unique.Add(resolved, name);
    }

    /// <summary>Gets declared collection item types without treating object or dynamic as exact item types.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The directly constructed source type.</param>
    /// <returns>Declared item types requiring independent CLR property lookup metadata.</returns>
    private static IEnumerable<ITypeSymbol> CollectionElementTypes(Compilation compilation, ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            if (IsUsableElementType(array.ElementType))
            {
                yield return array.ElementType;
            }

            yield break;
        }

        if (type is not INamedTypeSymbol named || named.SpecialType == SpecialType.System_String)
        {
            yield break;
        }

        var enumerable = compilation.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1");
        foreach (var contract in named.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, enumerable) &&
                contract.TypeArguments[0] is { } element && IsUsableElementType(element))
            {
                yield return element;
            }
        }
    }

    /// <summary>Checks whether a declared item type has a useful runtime identity.</summary>
    /// <param name="type">The declared item type.</param>
    /// <returns>Whether property metadata can help item lookup.</returns>
    private static bool IsUsableElementType(ITypeSymbol type) => type is not IDynamicTypeSymbol && type.SpecialType != SpecialType.System_Object;

    /// <summary>Writes runtime-equivalent C# type syntax, replacing only actual dynamic type symbols.</summary>
    /// <param name="type">The constructed source type.</param>
    /// <returns>A type name valid in typeof.</returns>
    private static string RuntimeTypeName(ITypeSymbol type)
    {
        var name = new StringBuilder();
        foreach (var part in type.ToDisplayParts(SymbolDisplayFormat.FullyQualifiedFormat))
        {
            _ = name.Append(part.Symbol is IDynamicTypeSymbol ? "object" : part.ToString());
        }

        return name.ToString();
    }

    /// <summary>Resolves generated type syntax in the consumer compilation.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="name">The generated type name.</param>
    /// <param name="location">The construction in the consumer source.</param>
    /// <returns>The resolved type, if available.</returns>
    private static ITypeSymbol? ResolveSourceType(Compilation compilation, string name, Location location)
    {
        if (location.SourceTree is null)
        {
            return null;
        }

        var syntax = SyntaxFactory.ParseTypeName(name);
        var model = compilation.GetSemanticModel(location.SourceTree);
        return model.GetSpeculativeTypeInfo(location.SourceSpan.Start, syntax, SpeculativeBindingOption.BindAsTypeOrNamespace).Type;
    }

    /// <summary>Compares CLR type identities while treating dynamic as System.Object.</summary>
    /// <param name="source">The constructed source type.</param>
    /// <param name="resolved">The type resolved from generated syntax.</param>
    /// <returns>Whether both types have the same runtime identity.</returns>
    private static bool SameRuntimeType(ITypeSymbol source, ITypeSymbol resolved)
    {
        if (source is IDynamicTypeSymbol)
        {
            return resolved.SpecialType == SpecialType.System_Object;
        }

        if (source is IArrayTypeSymbol sourceArray && resolved is IArrayTypeSymbol resolvedArray)
        {
            return sourceArray.Rank == resolvedArray.Rank && sourceArray.IsSZArray == resolvedArray.IsSZArray &&
                SameRuntimeType(sourceArray.ElementType, resolvedArray.ElementType);
        }

        return source is INamedTypeSymbol sourceNamed && resolved is INamedTypeSymbol resolvedNamed
            ? SameNamedRuntimeType(sourceNamed.TupleUnderlyingType ?? sourceNamed, resolvedNamed.TupleUnderlyingType ?? resolvedNamed)
            : SymbolEqualityComparer.Default.Equals(source, resolved);
    }

    /// <summary>Compares constructed named types, including their constructed containing types.</summary>
    /// <param name="source">The constructed source type.</param>
    /// <param name="resolved">The generated type.</param>
    /// <returns>Whether the named types have identical runtime identities.</returns>
    private static bool SameNamedRuntimeType(INamedTypeSymbol source, INamedTypeSymbol resolved)
    {
        if (!SameDefinition(source.OriginalDefinition, resolved.OriginalDefinition) ||
            source.TypeArguments.Length != resolved.TypeArguments.Length ||
            (source.ContainingType is null) != (resolved.ContainingType is null))
        {
            return false;
        }

        if (source.ContainingType is not null && !SameRuntimeType(source.ContainingType, resolved.ContainingType!))
        {
            return false;
        }

        for (var index = 0; index < source.TypeArguments.Length; index++)
        {
            if (!SameRuntimeType(source.TypeArguments[index], resolved.TypeArguments[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares definitions across the original and generated-scope compilations.</summary>
    /// <param name="source">The original type definition.</param>
    /// <param name="resolved">The definition from the augmented compilation.</param>
    /// <returns>Whether both symbols represent the same declaration or metadata type.</returns>
    private static bool SameDefinition(INamedTypeSymbol source, INamedTypeSymbol resolved)
    {
        if (SymbolEqualityComparer.Default.Equals(source, resolved))
        {
            return true;
        }

        if (!source.ContainingAssembly.Identity.Equals(resolved.ContainingAssembly.Identity))
        {
            return false;
        }

        foreach (var original in source.DeclaringSyntaxReferences)
        {
            foreach (var candidate in resolved.DeclaringSyntaxReferences)
            {
                if (original.SyntaxTree == candidate.SyntaxTree && original.Span == candidate.Span)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks whether a binding source can be named from generated assembly code.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The candidate type.</param>
    /// <returns>Whether the closed type is accessible using the global alias.</returns>
    private static bool AccessibleBindingSource(Compilation compilation, ITypeSymbol type)
    {
        if (type is IDynamicTypeSymbol)
        {
            return true;
        }

        if (type is IArrayTypeSymbol array)
        {
            return AccessibleBindingSource(compilation, array.ElementType);
        }

        if (type is not INamedTypeSymbol named || named.IsAnonymousType || named.TypeKind == TypeKind.Error || !AccessibleClosedType(compilation, named))
        {
            return false;
        }

        if (!HasGlobalAlias(compilation, named))
        {
            return false;
        }

        return (named.ContainingType is null || AccessibleBindingSource(compilation, named.ContainingType)) &&
            named.TypeArguments.All(argument => AccessibleBindingSource(compilation, argument));
    }

    /// <summary>Checks whether a referenced assembly is visible through the global alias.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The named type.</param>
    /// <returns>Whether generated source can use its fully qualified name.</returns>
    private static bool HasGlobalAlias(Compilation compilation, INamedTypeSymbol type)
    {
        var reference = compilation.GetMetadataReference(type.ContainingAssembly);
        return reference?.Properties.Aliases is not { IsDefaultOrEmpty: false } aliases || aliases.Contains("global");
    }

    /// <summary>Adds a source type's owner hierarchy and reachable converter targets.</summary>
    /// <param name="type">The source type.</param>
    /// <param name="owners">The unique initialization owners.</param>
    /// <param name="converters">The unique converter targets.</param>
    /// <param name="visitedCollections">The collection types already inspected.</param>
    /// <param name="compilation">The consumer compilation.</param>
    private static void CollectType(INamedTypeSymbol type, HashSet<INamedTypeSymbol> owners, HashSet<INamedTypeSymbol> converters, HashSet<ITypeSymbol> visitedCollections, Compilation compilation)
    {
        if (IsOwner(type))
        {
            for (var owner = type; owner is not null && owner.SpecialType != SpecialType.System_Object; owner = owner.BaseType)
            {
                _ = owners.Add(owner);
            }
        }

        AddConversionType(type, converters);
        CollectDictionaryKeys(type, converters, visitedCollections, compilation);
        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol property)
            {
                AddConversionType(property.Type, converters);
                CollectDictionaryKeys(property.Type, converters, visitedCollections, compilation);
            }
            else if (member is IFieldSymbol field && !IsFrameworkIdentityField(field))
            {
                AddConversionType(field.Type, converters);
                CollectDictionaryKeys(field.Type, converters, visitedCollections, compilation);
            }
        }
    }

    /// <summary>Discovers key conversion types in finite declared collection type shapes.</summary>
    /// <param name="type">The declared collection or nested type.</param>
    /// <param name="converters">The unique converter targets.</param>
    /// <param name="visited">The types already inspected.</param>
    /// <param name="compilation">The consumer compilation.</param>
    private static void CollectDictionaryKeys(ITypeSymbol type, HashSet<INamedTypeSymbol> converters, HashSet<ITypeSymbol> visited, Compilation compilation)
    {
        if (!visited.Add(type))
        {
            return;
        }

        if (type is IArrayTypeSymbol array)
        {
            CollectDictionaryKeys(array.ElementType, converters, visited, compilation);
            return;
        }

        if (type is not INamedTypeSymbol named)
        {
            return;
        }

        foreach (var argument in named.TypeArguments)
        {
            CollectDictionaryKeys(argument, converters, visited, compilation);
        }

        if (named.ContainingType is not null)
        {
            CollectDictionaryKeys(named.ContainingType, converters, visited, compilation);
        }

        var dictionaryCount = CollectDictionaryInterfaces(named, converters, compilation);
        if (!UsesConcreteDictionaryAdd(named, dictionaryCount, compilation))
        {
            return;
        }

        CollectDictionaryAddMethods(named, converters);
    }

    /// <summary>Checks XAML dictionary-before-collection classification and single-interface add precedence.</summary>
    /// <param name="type">The collection type.</param>
    /// <param name="dictionaryCount">The number of generic dictionary interfaces.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether concrete add signatures may determine the dictionary key.</returns>
    private static bool UsesConcreteDictionaryAdd(INamedTypeSymbol type, int dictionaryCount, Compilation compilation) =>
        dictionaryCount != 1 && IsEnumerable(type, compilation) &&
        (dictionaryCount > 0 || Implements(type, compilation.GetTypeByMetadataName("System.Collections.IDictionary")) ||
         (!Implements(type, compilation.GetTypeByMetadataName("System.Collections.IList")) &&
          !Implements(type, compilation.GetTypeByMetadataName("System.Collections.Generic.ICollection`1"))));

    /// <summary>Checks a non-generic or constructed generic interface contract.</summary>
    /// <param name="type">The candidate type.</param>
    /// <param name="definition">The interface definition, if available.</param>
    /// <returns>Whether the candidate implements the interface.</returns>
    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol? definition) => definition is not null &&
        (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, definition) ||
         type.AllInterfaces.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, definition)));

    /// <summary>Finds generic dictionary interfaces on a reachable type.</summary>
    /// <param name="named">The reachable type.</param>
    /// <param name="converters">The unique converter targets.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The number of applicable generic dictionary interfaces.</returns>
    private static int CollectDictionaryInterfaces(INamedTypeSymbol named, HashSet<INamedTypeSymbol> converters, Compilation compilation)
    {
        var dictionary = compilation.GetTypeByMetadataName("System.Collections.Generic.IDictionary`2");
        if (dictionary is null)
        {
            return 0;
        }

        if (AddDictionaryInterface(named, dictionary, converters))
        {
            return 1;
        }

        var count = 0;
        foreach (var candidate in named.AllInterfaces)
        {
            if (AddDictionaryInterface(candidate, dictionary, converters))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Finds custom dictionary add-method key types.</summary>
    /// <param name="named">The enumerable type.</param>
    /// <param name="converters">The unique converter targets.</param>
    private static void CollectDictionaryAddMethods(INamedTypeSymbol named, HashSet<INamedTypeSymbol> converters)
    {
        // The XAML collection reflector also permits enumerable custom types with Add(key, value).
        // Only inspect each finite declared/base shape; following method argument shapes recursively
        // can expand generic types without bound.
        for (var current = named; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers("Add"))
            {
                if (member is IMethodSymbol method && IsDictionaryAdd(method, named))
                {
                    AddConversionType(method.Parameters[0].Type, converters);
                }
            }
        }
    }

    /// <summary>Checks an accessible instance add signature.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="type">The requested collection type.</param>
    /// <returns>Whether the method can supply a dictionary key.</returns>
    private static bool IsDictionaryAdd(IMethodSymbol method, INamedTypeSymbol type) =>
        !method.IsStatic && method.Parameters.Length == DictionaryArity && IsAccessible(method, type);

    /// <summary>Checks the access levels admitted by the XAML reflector.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="type">The requested collection type.</param>
    /// <returns>Whether the method has an eligible access level.</returns>
    private static bool IsAccessible(IMethodSymbol method, INamedTypeSymbol type) => method.DeclaredAccessibility == Accessibility.Public ||
        (!IsPubliclyVisible(type) && method.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal);

    /// <summary>Checks whether a type and all its enclosing types are publicly visible.</summary>
    /// <param name="type">The requested type.</param>
    /// <returns>Whether reflection uses only public methods.</returns>
    private static bool IsPubliclyVisible(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }

            if (current.TypeArguments.Any(static argument => !IsVisibleArgument(argument)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks visibility of a constructed type argument.</summary>
    /// <param name="argument">The generic argument.</param>
    /// <returns>Whether the argument is publicly visible.</returns>
    private static bool IsVisibleArgument(ITypeSymbol argument) => argument switch
    {
        IDynamicTypeSymbol => true,
        IArrayTypeSymbol array => IsVisibleArgument(array.ElementType),
        INamedTypeSymbol named => IsPubliclyVisible(named),
        _ => false,
    };

    /// <summary>Adds the key of a constructed generic dictionary interface.</summary>
    /// <param name="candidate">The candidate interface.</param>
    /// <param name="definition">The generic dictionary definition.</param>
    /// <param name="converters">The unique converter targets.</param>
    /// <returns>Whether the candidate is a generic dictionary interface.</returns>
    private static bool AddDictionaryInterface(INamedTypeSymbol candidate, INamedTypeSymbol definition, HashSet<INamedTypeSymbol> converters)
    {
        if (!SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, definition))
        {
            return false;
        }

        AddConversionType(candidate.TypeArguments[0], converters);
        return true;
    }

    /// <summary>Checks the enumerable contract used by XAML collection discovery.</summary>
    /// <param name="type">The candidate collection.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the type has an enumerable interface or an accessible enumerator method.</returns>
    private static bool IsEnumerable(INamedTypeSymbol type, Compilation compilation)
    {
        var enumerable = compilation.GetTypeByMetadataName("System.Collections.IEnumerable");
        if (enumerable is not null && (SymbolEqualityComparer.Default.Equals(type, enumerable) ||
            type.AllInterfaces.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, enumerable))))
        {
            return true;
        }

        var enumerator = compilation.GetTypeByMetadataName("System.Collections.IEnumerator");
        return enumerator is not null && HasEnumeratorMethod(type, enumerator);
    }

    /// <summary>Checks the structural enumerator route supported by XAML.</summary>
    /// <param name="type">The candidate collection.</param>
    /// <param name="enumerator">The non-generic enumerator contract.</param>
    /// <returns>Whether an eligible method exists.</returns>
    private static bool HasEnumeratorMethod(INamedTypeSymbol type, INamedTypeSymbol enumerator)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers("GetEnumerator"))
            {
                if (member is IMethodSymbol method && IsEnumeratorMethod(method, type, enumerator))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks one structural enumerator method.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="type">The requested collection type.</param>
    /// <param name="enumerator">The non-generic enumerator contract.</param>
    /// <returns>Whether the method has the expected shape.</returns>
    private static bool IsEnumeratorMethod(IMethodSymbol method, INamedTypeSymbol type, INamedTypeSymbol enumerator) =>
        !method.IsStatic && method.Parameters.IsEmpty && IsAccessible(method, type) && method.ReturnType is INamedTypeSymbol result &&
        (SymbolEqualityComparer.Default.Equals(result, enumerator) || result.AllInterfaces.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, enumerator)));

    /// <summary>Identifies dependency objects and static attached-property or routed-event owners.</summary>
    /// <param name="type">The candidate owner.</param>
    /// <returns>Whether its static initialization can register framework identities.</returns>
    private static bool IsOwner(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == "System.Windows.DependencyObject")
            {
                return true;
            }
        }

        return type.GetMembers().Any(static member => member is IFieldSymbol field && IsFrameworkIdentityField(field));
    }

    /// <summary>Identifies static framework registration identities rather than conversion targets.</summary>
    /// <param name="field">The candidate field.</param>
    /// <returns>Whether the field holds a framework identity.</returns>
    private static bool IsFrameworkIdentityField(IFieldSymbol field) => field.IsStatic
        && field.Type.ToDisplayString() is "System.Windows.DependencyProperty" or "System.Windows.DependencyPropertyKey" or "System.Windows.RoutedEvent";

    /// <summary>Registers public method metadata for discoverable dependency-property field owners.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="owners">The discovered owner hierarchy.</param>
    private static void AppendPropertyOwnerMethods(in SourceProductionContext context, Compilation compilation, StringBuilder source, Dictionary<INamedTypeSymbol, Location> owners)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.RuntimeTypeRegistry");
        if (registry is null)
        {
            return;
        }

        var hasRegistration = false;
        var typeContract = compilation.GetTypeByMetadataName("System.Type");
        foreach (var member in registry.GetMembers("RegisterPublicMethodLookup"))
        {
            hasRegistration |= IsPublicMethodRegistration(member, typeContract);
        }

        if (!hasRegistration)
        {
            return;
        }

        List<INamedTypeSymbol> ordered = [];
        foreach (var owner in owners.Keys)
        {
            if (HasDependencyPropertyField(owner))
            {
                ordered.Add(owner);
            }
        }

        ordered.Sort(static (left, right) => StringComparer.Ordinal.Compare(
            left.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            right.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
        var resolvedTypes = ResolveRegistrationTypes(compilation, ordered);
        var emitted = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        for (var index = 0; index < ordered.Count; index++)
        {
            var type = ordered[index];
            var resolved = ResolveRegistration(context, compilation, type, resolvedTypes[index], owners[type], "RPF.RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(T))");
            if (resolved is not null && emitted.Add(resolved))
            {
                _ = source.Append("        global::RPF.RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(").Append(RuntimeTypeName(type)).Append("));\n");
            }
        }
    }

    /// <summary>Checks that the target registry supports the generated non-generic registration call.</summary>
    /// <param name="member">The registry member.</param>
    /// <param name="typeContract">The compilation's System.Type contract.</param>
    /// <returns>Whether the member can be called with one type argument.</returns>
    private static bool IsPublicMethodRegistration(ISymbol member, INamedTypeSymbol? typeContract) =>
        member is IMethodSymbol { IsStatic: true, ReturnsVoid: true, Arity: 0, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 } method &&
        method.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, typeContract);

    /// <summary>Checks whether a type declares a dependency-property identity field.</summary>
    /// <param name="owner">The candidate declaring type.</param>
    /// <returns>Whether the type declares a static dependency-property field.</returns>
    private static bool HasDependencyPropertyField(INamedTypeSymbol owner)
    {
        foreach (var member in owner.GetMembers())
        {
            if (member is IFieldSymbol { IsStatic: true } field &&
                field.Type.ToDisplayString() is "System.Windows.DependencyProperty" or "System.Windows.DependencyPropertyKey")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Retains enum conversion and converter attributes on property, field, and declared types.</summary>
    /// <param name="type">The candidate conversion type.</param>
    /// <param name="converters">The unique conversion types.</param>
    private static void AddConversionType(ITypeSymbol type, HashSet<INamedTypeSymbol> converters)
    {
        if (type is INamedTypeSymbol nullable && nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            AddConversionType(nullable.TypeArguments[0], converters);
        }

        if (type is not INamedTypeSymbol named || named.IsStatic || (named.TypeKind != TypeKind.Enum && !HasConverter(named) && !HasPublicParse(named)))
        {
            return;
        }

        _ = converters.Add(named);
    }

    /// <summary>Checks inherited converter attributes without loading target assemblies.</summary>
    /// <param name="type">The candidate conversion type.</param>
    /// <returns>Whether the type or one of its bases declares a converter.</returns>
    private static bool HasConverter(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "System.ComponentModel.TypeConverterAttribute"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Identifies plain application types whose public Parse method participates in default binding conversion.</summary>
    /// <param name="type">The candidate conversion type.</param>
    /// <returns>Whether the type exposes a public static Parse method.</returns>
    private static bool HasPublicParse(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers("Parse"))
            {
                if (member is IMethodSymbol method && method.IsStatic && method.DeclaredAccessibility == Accessibility.Public)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Writes deterministic registrations or an actionable accessibility diagnostic.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="types">The candidate registration types.</param>
    /// <param name="initializer">Whether the registrations run owner initializers.</param>
    private static void AppendRegistrations(in SourceProductionContext context, Compilation compilation, StringBuilder source, Dictionary<INamedTypeSymbol, Location> types, bool initializer)
    {
        var ordered = new List<INamedTypeSymbol>(types.Keys);
        ordered.Sort(static (left, right) => StringComparer.Ordinal.Compare(
            left.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            right.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
        var resolvedTypes = ResolveRegistrationTypes(compilation, ordered);
        var emitted = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        for (var index = 0; index < ordered.Count; index++)
        {
            var type = ordered[index];
            AppendRegistration(context, compilation, source, type, (types[type], resolvedTypes[index]), initializer, emitted);
        }
    }

    /// <summary>Resolves candidate names in a separate file with the same scope as generated code.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="types">The candidate types in registration order.</param>
    /// <returns>Types resolved in the generated file, including errors for invalid names.</returns>
    private static List<ITypeSymbol?> ResolveRegistrationTypes(Compilation compilation, IReadOnlyList<ITypeSymbol> types)
    {
        if (types.Count == 0)
        {
            return [];
        }

        var probeName = new StringBuilder("RpfRegistrationIdentityProbe");
        while (HasGlobalMember(compilation, probeName.ToString()))
        {
            _ = probeName.Append('_');
        }

        var source = new StringBuilder("internal static class ").Append(probeName).Append(" { static void Check() {\n");
        foreach (var type in types)
        {
            _ = source.Append("_ = typeof(").Append(RuntimeTypeName(type)).Append(");\n");
        }

        _ = source.Append("} }");
        using var trees = compilation.SyntaxTrees.GetEnumerator();
        var options = trees.MoveNext() ? trees.Current.Options as CSharpParseOptions : null;
        var probePath = new StringBuilder("RpfRuntimeIdentityProbe.g.cs");
        while (HasTreePath(compilation, probePath.ToString()))
        {
            _ = probePath.Append('_');
        }

        var tree = CSharpSyntaxTree.ParseText(source.ToString(), options, path: probePath.ToString());
        var augmented = compilation.AddSyntaxTrees(tree);
        var model = augmented.GetSemanticModel(tree);
        var resolved = new List<ITypeSymbol?>(types.Count);
        foreach (var node in tree.GetRoot().DescendantNodes())
        {
            if (node is TypeOfExpressionSyntax expression)
            {
                resolved.Add(model.GetTypeInfo(expression.Type).Type);
            }
        }

        return resolved;
    }

    /// <summary>Checks whether a name is already occupied in the compilation's global namespace.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="name">The proposed probe class name.</param>
    /// <returns>Whether a global namespace or type has the name.</returns>
    private static bool HasGlobalMember(Compilation compilation, string name)
    {
        using var members = compilation.GlobalNamespace.GetMembers(name).GetEnumerator();
        return members.MoveNext();
    }

    /// <summary>Checks whether the probe path would coincide with a consumer source file.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="path">The proposed probe file path.</param>
    /// <returns>Whether a source tree already uses the path.</returns>
    private static bool HasTreePath(Compilation compilation, string path)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (string.Equals(tree.FilePath, path, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes one supported registration while explaining unsupported or inaccessible types.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="type">The candidate registration type.</param>
    /// <param name="resolution">The consumer declaration and the type bound in generated scope.</param>
    /// <param name="initializer">Whether the registration runs an owner initializer.</param>
    /// <param name="emitted">Runtime identities already emitted.</param>
    private static void AppendRegistration(
        in SourceProductionContext context,
        Compilation compilation,
        StringBuilder source,
        INamedTypeSymbol type,
        (Location Location, ITypeSymbol? ResolvedType) resolution,
        bool initializer,
        HashSet<ITypeSymbol> emitted)
    {
        if (!initializer && type.IsRefLikeType)
        {
            context.ReportDiagnostic(Diagnostic.Create(RefLikeConversionUnsupported, type.Locations.FirstOrDefault(), type.ToDisplayString()));
            return;
        }

        var method = initializer ? "RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(T))" : "RPF.RuntimeTypeRegistration<T>.RegisterConverter()";
        var name = RuntimeTypeName(type);
        var resolved = ResolveRegistration(context, compilation, type, resolution.ResolvedType, resolution.Location, method);
        if (resolved is null || !emitted.Add(resolved))
        {
            return;
        }

        _ = source.Append(initializer ? "        " : "            ");
        if (initializer)
        {
            _ = source.Append("global::RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(").Append(name).Append("));\n");
        }
        else
        {
            _ = source.Append("global::RPF.RuntimeTypeRegistration<").Append(name).Append(">.RegisterConverter();\n");
        }
    }

    /// <summary>Validates that a candidate can be safely named from generated code.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The discovered registration type.</param>
    /// <param name="resolved">The type bound in the generated file's scope.</param>
    /// <param name="location">The source declaration that uses the type.</param>
    /// <param name="method">The manual registration API.</param>
    /// <returns>The matching runtime type, or null when it cannot be named safely.</returns>
    private static ITypeSymbol? ResolveRegistration(
        in SourceProductionContext context,
        Compilation compilation,
        INamedTypeSymbol type,
        ITypeSymbol? resolved,
        Location location,
        string method)
    {
        if (!AccessibleClosedType(compilation, type))
        {
            if (SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly))
            {
                context.ReportDiagnostic(Diagnostic.Create(ExplicitRegistrationRequired, type.Locations.FirstOrDefault(), type.ToDisplayString(), method));
            }

            return null;
        }

        if (!AccessibleBindingSource(compilation, type) || resolved is null || !SameRuntimeType(type, resolved))
        {
            context.ReportDiagnostic(Diagnostic.Create(ExplicitRegistrationRequired, location, type.ToDisplayString(), method));
            return null;
        }

        return resolved;
    }

    /// <summary>Requires a type that assembly-level generated code can name without open type parameters.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The candidate registration type.</param>
    /// <returns>Whether generated source can name the type.</returns>
    private static bool AccessibleClosedType(Compilation compilation, INamedTypeSymbol type)
    {
        if (!compilation.IsSymbolAccessibleWithin(type, compilation.Assembly) || type.IsFileLocal || type.IsUnboundGenericType)
        {
            return false;
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.TypeArguments.Any(ContainsTypeParameter))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Rejects open type parameters nested inside constructed generic arguments or arrays.</summary>
    /// <param name="type">The candidate generic argument.</param>
    /// <returns>Whether the type still contains an unbound type parameter.</returns>
    private static bool ContainsTypeParameter(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter)
            || (named.ContainingType is not null && ContainsTypeParameter(named.ContainingType)),
        _ => false,
    };

    /// <summary>Retains an exact source type and its assignment location.</summary>
    private sealed class BindingSourceCandidate
    {
        /// <summary>Initializes a new instance of the <see cref="BindingSourceCandidate"/> class.</summary>
        /// <param name="type">The exact source type.</param>
        /// <param name="location">The construction location.</param>
        /// <param name="items">Directly constructed collection items with known runtime identity.</param>
        internal BindingSourceCandidate(ITypeSymbol type, Location location, ImmutableArray<(ITypeSymbol Type, Location Location)> items)
        {
            Type = type;
            Location = location;
            Items = items;
        }

        /// <summary>Gets the source type.</summary>
        internal ITypeSymbol Type { get; }

        /// <summary>Gets the construction location.</summary>
        internal Location Location { get; }

        /// <summary>Gets directly constructed initializer items.</summary>
        internal ImmutableArray<(ITypeSymbol Type, Location Location)> Items { get; }
    }
}
