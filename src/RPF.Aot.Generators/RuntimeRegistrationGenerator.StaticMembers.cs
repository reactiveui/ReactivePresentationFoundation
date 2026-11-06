// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Finds statically named owners of XAML static extensions.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Finds a direct typeof assignment to the actual StaticExtension member type property.</summary>
    /// <param name="syntax">The candidate assignment and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The exact requested owner and its source location, if known.</returns>
    private static StaticMemberOwner? FindStaticMemberOwner(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var assignment = (AssignmentExpressionSyntax)syntax.Node;
        if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
            UnwrapParentheses(assignment.Right) is not TypeOfExpressionSyntax typeOf ||
            syntax.SemanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is not IPropertySymbol property)
        {
            return null;
        }

        if (!IsStaticMemberProperty(syntax.SemanticModel.Compilation, property))
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return type is null || type.TypeKind == TypeKind.Error ? null : new(type, typeOf.GetLocation());
    }

    /// <summary>Checks the framework property and the matching registration contract.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="property">The assigned property.</param>
    /// <returns>Whether the assignment uses the expected System.Xaml API.</returns>
    private static bool IsStaticMemberProperty(Compilation compilation, IPropertySymbol property)
    {
        var extension = compilation.GetTypeByMetadataName("System.Windows.Markup.StaticExtension");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlStaticMemberRegistry");
        return extension is not null && registry is not null && property.Name == "MemberType" &&
            !property.IsStatic && property.Type.ToDisplayString() == "System.Type" &&
            SymbolEqualityComparer.Default.Equals(property.ContainingType, extension) &&
            SymbolEqualityComparer.Default.Equals(extension.ContainingAssembly, registry.ContainingAssembly) &&
            HasStaticMemberRegistration(registry);
    }

    /// <summary>Checks that the matching registry exposes the supported public method.</summary>
    /// <param name="registry">The candidate registration type.</param>
    /// <returns>Whether the expected method is available.</returns>
    private static bool HasStaticMemberRegistration(INamedTypeSymbol registry)
    {
        foreach (var member in registry.GetMembers("Register"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public } method &&
                method.Arity == 0 && method.Parameters.Length == 1 && method.Parameters[0].RefKind == RefKind.None &&
                method.Parameters[0].Type.ToDisplayString() == "System.Type")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits discoverable static owners without requiring WindowsBase in the consumer.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">Directly assigned owner types.</param>
    private static void GenerateStaticMemberRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsDefaultOrEmpty)
        {
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlStaticMemberRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        AppendStaticMemberSource(context, compilation, registrations);
    }

    /// <summary>Validates and orders static owner references from the consumer.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered owners.</param>
    /// <param name="registrationApi">The explicit registration API shown in diagnostics.</param>
    /// <returns>Distinct, valid generated type names.</returns>
    private static List<string> CollectStaticMemberRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<StaticMemberOwner?> candidates,
        string registrationApi)
    {
        var distinct = new Dictionary<ITypeSymbol, Location>(SymbolEqualityComparer.Default);
        foreach (var candidate in candidates)
        {
            if (candidate is not null && !distinct.ContainsKey(candidate.Type))
            {
                distinct.Add(candidate.Type, candidate.Location);
            }
        }

        var ordered = new List<ITypeSymbol>(distinct.Keys);
        ordered.Sort(static (left, right) => StringComparer.Ordinal.Compare(RuntimeTypeName(left), RuntimeTypeName(right)));
        var resolved = ResolveRegistrationTypes(compilation, ordered);
        var registrations = new List<string>();
        var emitted = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        for (var index = 0; index < ordered.Count; index++)
        {
            var type = ordered[index];
            if (!AccessibleBindingSource(compilation, type) || ContainsDiagnosticReference(type) ||
                resolved[index] is not { } generatedType || !SameRuntimeType(type, generatedType))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ExplicitRegistrationRequired,
                    distinct[type],
                    type.ToDisplayString(),
                    registrationApi));
                continue;
            }

            if (emitted.Add(generatedType))
            {
                registrations.Add(RuntimeTypeName(type));
            }
        }

        return registrations;
    }

    /// <summary>Writes a guarded module initializer for the resolved owner names.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registrations">The generated type names.</param>
    private static void AppendStaticMemberSource(in SourceProductionContext context, Compilation compilation, List<string> registrations)
    {
        var className = new StringBuilder("RpfGeneratedStaticMemberRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (global::System.AppContext.TryGetSwitch(\"RPF.ReflectionFallbackEnabled\", out var enabled) ")
            .Append("? !enabled : !global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)\n")
            .Append("        {\n");
        foreach (var registration in registrations)
        {
            _ = source.Append("            global::RPF.XamlStaticMemberRegistry.Register(typeof(").Append(registration).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfStaticMemberRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Rejects generated type references that can produce obsolete or experimental diagnostics.</summary>
    /// <param name="type">The owner or one of its component types.</param>
    /// <returns>Whether generated source would reference such a declaration.</returns>
    private static bool ContainsDiagnosticReference(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => ContainsDiagnosticReference(array.ElementType),
        INamedTypeSymbol named => NamedTypeHasDiagnosticReference(named),
        _ => false,
    };

    /// <summary>Checks a named type, its containing type and generic arguments.</summary>
    /// <param name="type">The named type.</param>
    /// <returns>Whether it has a diagnostic-producing component.</returns>
    private static bool NamedTypeHasDiagnosticReference(INamedTypeSymbol type)
    {
        if (RequiresNameOnlyReference(type) || (type.ContainingType is not null && ContainsDiagnosticReference(type.ContainingType)))
        {
            return true;
        }

        foreach (var argument in type.TypeArguments)
        {
            if (ContainsDiagnosticReference(argument))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Records a direct static owner and its consumer use site.</summary>
    private sealed class StaticMemberOwner
    {
        /// <summary>Initializes a new instance of the <see cref="StaticMemberOwner"/> class.</summary>
        /// <param name="type">The exact assigned type.</param>
        /// <param name="location">The typeof expression.</param>
        internal StaticMemberOwner(ITypeSymbol type, Location location)
        {
            Type = type;
            Location = location;
        }

        /// <summary>Gets the requested runtime type.</summary>
        internal ITypeSymbol Type { get; }

        /// <summary>Gets the originating expression.</summary>
        internal Location Location { get; }
    }
}
