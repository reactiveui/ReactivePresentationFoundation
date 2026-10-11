// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Preserves reflection inputs explicitly established by dependency-property registration.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The owner type parameter ordinal.</summary>
    private const int RegistrationOwnerOrdinal = 2;

    /// <summary>The reflection type contract.</summary>
    private const string ReflectionTypeContract = "System.Type";

    /// <summary>The runtime registry metadata name.</summary>
    private const string ReflectionRegistryName = "RPF.RuntimeTypeRegistry";

    /// <summary>The reflection input registration method.</summary>
    private const string ReflectionInputMethod = "RegisterReflectionTypeInput";

    /// <summary>The required three-parameter registration count.</summary>
    private const int BasicParameterCount = 3;

    /// <summary>The registration count with metadata.</summary>
    private const int MetadataParameterCount = 4;

    /// <summary>The registration count with validation.</summary>
    private const int ValidatedParameterCount = 5;

    /// <summary>The known-empty convention method registry.</summary>
    private const string EmptySpecialMethodsRegistration = "RegisterNoSpecialMethods";

    /// <summary>The regular registration method name.</summary>
    private const string RegisterName = "Register";

    /// <summary>The attached registration method name.</summary>
    private const string RegisterAttachedName = "RegisterAttached";

    /// <summary>The read-only registration method name.</summary>
    private const string RegisterReadOnlyName = "RegisterReadOnly";

    /// <summary>The read-only attached registration method name.</summary>
    private const string RegisterAttachedReadOnlyName = "RegisterAttachedReadOnly";

    /// <summary>Collects array element types for runtime registration.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeArrayRegistrations(in IncrementalGeneratorInitializationContext context)
    {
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
    }

    /// <summary>Collects direct calls to the dependency-property registration contract.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeReflectionTypeInputs(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: RegisterName or RegisterAttachedName or RegisterReadOnlyName or RegisterAttachedReadOnlyName }
                    or IdentifierNameSyntax { Identifier.ValueText: RegisterName or RegisterAttachedName or RegisterReadOnlyName or RegisterAttachedReadOnlyName },
            },
            FindDependencyPropertyValueType).Where(static candidate => candidate is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates), static (output, input) =>
            GenerateReflectionTypeInputs(output, input.Left, input.Right));
        var owners = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: RegisterName or RegisterAttachedName or RegisterReadOnlyName or RegisterAttachedReadOnlyName }
                    or IdentifierNameSyntax { Identifier.ValueText: RegisterName or RegisterAttachedName or RegisterReadOnlyName or RegisterAttachedReadOnlyName },
            },
            static (syntax, cancellationToken) => FindDependencyPropertyType(syntax, RegistrationOwnerOrdinal, cancellationToken))
            .Where(static candidate => candidate is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(owners), static (output, input) =>
            GenerateDependencyPropertyOwnerInputs(output, input.Left, input.Right));
    }

    /// <summary>Resolves the exact propertyType argument on the real framework method.</summary>
    /// <param name="syntax">The candidate invocation and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The exact value type, when established directly.</returns>
    private static StaticMemberOwner? FindDependencyPropertyValueType(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
        => FindDependencyPropertyType(syntax, 1, cancellationToken);

    /// <summary>Resolves an explicitly supplied registration type by its bound parameter.</summary>
    /// <param name="syntax">The candidate invocation.</param>
    /// <param name="ordinal">The registration parameter ordinal.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The exact type and use site.</returns>
    private static StaticMemberOwner? FindDependencyPropertyType(GeneratorSyntaxContext syntax, int ordinal, System.Threading.CancellationToken cancellationToken)
    {
        var model = syntax.SemanticModel;
        if (model.GetOperation(syntax.Node, cancellationToken) is not IInvocationOperation operation ||
            !IsDependencyPropertyRegistration(operation.TargetMethod, model.Compilation))
        {
            return null;
        }

        foreach (var argument in operation.Arguments)
        {
            if (argument.Parameter?.Ordinal == ordinal && argument.Syntax is ArgumentSyntax argumentSyntax &&
                FindSchemaTypeOf(model, argumentSyntax.Expression, cancellationToken) is { } typeOf &&
                model.GetTypeInfo(typeOf.Type, cancellationToken).Type is { TypeKind: not TypeKind.Error } type)
            {
                return new(type, typeOf.GetLocation());
            }
        }

        return null;
    }

    /// <summary>Preserves actual registration owners even when another type declares the property field.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">Explicit owner arguments.</param>
    private static void GenerateDependencyPropertyOwnerInputs(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsEmpty || !HasReflectionTypeInputApi(compilation) || compilation.GetTypeByMetadataName(ReflectionRegistryName) is not { } registry)
        {
            return;
        }

        var name = new StringBuilder("RpfGeneratedDependencyPropertyOwnerInputs");
        while (HasGlobalMember(compilation, name.ToString()))
        {
            _ = name.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(name)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        var typeContract = compilation.GetTypeByMetadataName(ReflectionTypeContract);
        var hasEmptyMethod = registry.GetMembers(EmptySpecialMethodsRegistration).Any(member => IsPublicMethodRegistration(member, typeContract));

        foreach (var methodName in new[] { ReflectionInputMethod, "RegisterPublicMethodLookup", "RegisterSpecialMethodInput", "RegisterSpecialMethodLookup", EmptySpecialMethodsRegistration })
        {
            if (!registry.GetMembers(methodName).Any(member => IsPublicMethodRegistration(member, typeContract)))
            {
                continue;
            }

            var selected = candidates.Where(candidate => SelectDependencyPropertyOwner(candidate, methodName, hasEmptyMethod)).ToImmutableArray();
            if (!CanReferenceReflectionRegistry(context, compilation, registry, selected, methodName))
            {
                continue;
            }

            foreach (var type in CollectStaticMemberRegistrations(context, compilation, selected, $"RPF.RuntimeTypeRegistry.{methodName}(typeof(T))"))
            {
                _ = source.Append("        global::RPF.RuntimeTypeRegistry.").Append(methodName).Append("(typeof(").Append(type).Append("));\n");
            }
        }

        _ = source.Append("    }\n}\n");
        context.AddSource("RpfDependencyPropertyOwnerInputs.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Selects exact owners for full or known-empty convention lookup.</summary>
    /// <param name="candidate">The exact owner argument.</param>
    /// <param name="methodName">The registration API.</param>
    /// <param name="hasEmptyMethod">Whether known-empty lookup is available.</param>
    /// <returns>Whether this API should preserve the owner.</returns>
    private static bool SelectDependencyPropertyOwner(StaticMemberOwner? candidate, string methodName, bool hasEmptyMethod)
    {
        var empty = candidate?.Type is INamedTypeSymbol named && !HasSpecialConventionMethods(named);
        return (methodName != EmptySpecialMethodsRegistration || empty) && (methodName != "RegisterSpecialMethodLookup" || !hasEmptyMethod || !empty);
    }

    /// <summary>Checks the method against the dependency-property registration contract.</summary>
    /// <param name="method">The invoked method.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the method is a supported registration method.</returns>
    private static bool IsDependencyPropertyRegistration(IMethodSymbol method, Compilation compilation)
    {
        var dependencyProperty = compilation.GetTypeByMetadataName("System.Windows.DependencyProperty");
        if (dependencyProperty is null || method is not { IsStatic: true, Arity: 0, DeclaredAccessibility: Accessibility.Public } ||
            !IsRegistrationMethodName(method.Name) ||
            !SymbolEqualityComparer.Default.Equals(method.ContainingType, dependencyProperty) ||
            !HasRegistrationParameters(method, compilation))
        {
            return false;
        }

        var typeContract = compilation.GetTypeByMetadataName(ReflectionTypeContract);
        var returnContract = method.Name is RegisterReadOnlyName or RegisterAttachedReadOnlyName
            ? compilation.GetTypeByMetadataName("System.Windows.DependencyPropertyKey")
            : dependencyProperty;
        return SymbolEqualityComparer.Default.Equals(method.ReturnType, returnContract) &&
            SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, typeContract) &&
            SymbolEqualityComparer.Default.Equals(method.Parameters[2].Type, typeContract);
    }

    /// <summary>Checks whether the name identifies a registration method.</summary>
    /// <param name="name">The method name.</param>
    /// <returns>Whether the name is supported.</returns>
    private static bool IsRegistrationMethodName(string name) =>
        name is RegisterName or RegisterAttachedName or RegisterReadOnlyName or RegisterAttachedReadOnlyName;

    /// <summary>Checks the complete registration overload signature.</summary>
    /// <param name="method">The invoked method.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the required parameters are present.</returns>
    private static bool HasRegistrationParameters(IMethodSymbol method, Compilation compilation)
    {
        var parameters = method.Parameters;
        if (!HasRegistrationParameterCount(method) || parameters.Any(static parameter => parameter.RefKind != RefKind.None) ||
            parameters[0].Type.SpecialType != SpecialType.System_String ||
            parameters[1].Name != "propertyType" || parameters[2].Name != "ownerType")
        {
            return false;
        }

        return (parameters.Length < MetadataParameterCount || SymbolEqualityComparer.Default.Equals(parameters[3].Type, compilation.GetTypeByMetadataName("System.Windows.PropertyMetadata"))) &&
            (parameters.Length < ValidatedParameterCount || SymbolEqualityComparer.Default.Equals(parameters[4].Type, compilation.GetTypeByMetadataName("System.Windows.ValidateValueCallback")));
    }

    /// <summary>Checks the allowed argument counts for the registration variant.</summary>
    /// <param name="method">The registration method.</param>
    /// <returns>Whether its parameter count is supported.</returns>
    private static bool HasRegistrationParameterCount(IMethodSymbol method) => method.Parameters.Length switch
    {
        BasicParameterCount => method.Name is RegisterName or RegisterAttachedName,
        MetadataParameterCount or ValidatedParameterCount => true,
        _ => false,
    };

    /// <summary>Writes validated registrations for property value types.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">Directly established value types.</param>
    private static void GenerateReflectionTypeInputs(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (!HasReflectionTypeInputApi(compilation) || compilation.GetTypeByMetadataName(ReflectionRegistryName) is not { } registry ||
            !CanReferenceReflectionRegistry(context, compilation, registry, candidates, ReflectionInputMethod))
        {
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var name = new StringBuilder("RpfGeneratedReflectionTypeInputs");
        while (HasGlobalMember(compilation, name.ToString()))
        {
            _ = name.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(name)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("        global::RPF.RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("    }\n}\n");
        context.AddSource("RpfReflectionTypeInputs.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Registers every existing discovered owner as a reflection input.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated registration builder.</param>
    /// <param name="owners">The previously discovered owner hierarchy.</param>
    private static void AppendOwnerReflectionTypeInputs(in SourceProductionContext context, Compilation compilation, StringBuilder source, Dictionary<INamedTypeSymbol, Location> owners)
    {
        if (!HasReflectionTypeInputApi(compilation) || compilation.GetTypeByMetadataName(ReflectionRegistryName) is not { } registry)
        {
            return;
        }

        var candidates = ImmutableArray.CreateBuilder<StaticMemberOwner?>(owners.Count);
        foreach (var pair in owners)
        {
            candidates.Add(new(pair.Key, pair.Value));
        }

        var selected = candidates.MoveToImmutable();
        if (!CanReferenceReflectionRegistry(context, compilation, registry, selected, ReflectionInputMethod))
        {
            return;
        }

        foreach (var type in CollectStaticMemberRegistrations(context, compilation, selected, "RPF.RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(T))"))
        {
            _ = source.Append("        global::RPF.RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(").Append(type).Append("));\n");
        }
    }

    /// <summary>Ensures the generated global registry reference binds to the discovered type.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registry">The discovered registry.</param>
    /// <param name="candidates">The discovered types.</param>
    /// <param name="methodName">The registration method.</param>
    /// <returns>Whether the registry can be referenced safely.</returns>
    private static bool CanReferenceReflectionRegistry(
        in SourceProductionContext context,
        Compilation compilation,
        INamedTypeSymbol registry,
        ImmutableArray<StaticMemberOwner?> candidates,
        string methodName)
    {
        if (candidates.IsDefaultOrEmpty)
        {
            return false;
        }

        var resolved = ResolveRegistrationTypes(compilation, [registry]);
        if (compilation.IsSymbolAccessibleWithin(registry, compilation.Assembly) &&
            resolved.Count == 1 && resolved[0] is { } rebound && SameRuntimeType(registry, rebound))
        {
            return true;
        }

        foreach (var candidate in candidates)
        {
            if (candidate is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(ExplicitRegistrationRequired, candidate.Location, candidate.Type.ToDisplayString(), $"RPF.RuntimeTypeRegistry.{methodName}(typeof(T))"));
                break;
            }
        }

        return false;
    }

    /// <summary>Checks the optional registry method before emitting calls.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>Whether the compatible public API is available.</returns>
    private static bool HasReflectionTypeInputApi(Compilation compilation)
    {
        if (compilation.GetTypeByMetadataName(ReflectionRegistryName) is not { } registry)
        {
            return false;
        }

        var type = compilation.GetTypeByMetadataName(ReflectionTypeContract);
        foreach (var member in registry.GetMembers(ReflectionInputMethod))
        {
            if (IsPublicMethodRegistration(member, type))
            {
                return true;
            }
        }

        return false;
    }
}
