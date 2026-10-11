// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace RPF.Aot.Generators;

/// <summary>Emits runtime registration metadata for dependency-property convention methods.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Registers public method metadata for discoverable dependency-property field owners.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="owners">The discovered owner hierarchy.</param>
    /// <param name="methodName">The optional registry method.</param>
    /// <param name="special">Whether fieldless dependency objects also participate.</param>
    private static void AppendPropertyOwnerMethods(
        in SourceProductionContext context,
        Compilation compilation,
        StringBuilder source,
        Dictionary<INamedTypeSymbol, Location> owners,
        string methodName,
        bool special)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.RuntimeTypeRegistry");
        if (registry is null)
        {
            return;
        }

        var typeContract = compilation.GetTypeByMetadataName("System.Type");
        var hasMethod = registry.GetMembers(methodName).Any(member => IsPublicMethodRegistration(member, typeContract));
        var hasEmptyMethod = methodName == "RegisterSpecialMethodLookup" &&
            registry.GetMembers("RegisterNoSpecialMethods").Any(member => IsPublicMethodRegistration(member, typeContract));
        if (!hasMethod && !hasEmptyMethod)
        {
            return;
        }

        List<INamedTypeSymbol> ordered = [];
        foreach (var owner in owners.Keys)
        {
            if (IsMethodOwner(owner, special))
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
            AppendPropertyOwnerMethod(context, compilation, source, type, (owners[type], resolvedTypes[index]), emitted, (methodName, hasMethod, hasEmptyMethod));
        }
    }

    /// <summary>Writes a compatible registration for one resolved owner.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source builder.</param>
    /// <param name="type">The discovered owner.</param>
    /// <param name="resolution">The location and resolved type.</param>
    /// <param name="emitted">Already emitted identities.</param>
    /// <param name="contract">The normal registry method and available compatible methods.</param>
    private static void AppendPropertyOwnerMethod(
        in SourceProductionContext context,
        Compilation compilation,
        StringBuilder source,
        INamedTypeSymbol type,
        (Location Location, ITypeSymbol? ResolvedType) resolution,
        HashSet<ITypeSymbol> emitted,
        (string MethodName, bool HasMethod, bool HasEmptyMethod) contract)
    {
        var registrationMethod = contract.HasEmptyMethod && !HasSpecialConventionMethods(type) ? "RegisterNoSpecialMethods" : contract.MethodName;
        if (registrationMethod == contract.MethodName && !contract.HasMethod)
        {
            return;
        }

        var resolved = ResolveRegistration(context, compilation, type, resolution.ResolvedType, resolution.Location, $"RPF.RuntimeTypeRegistry.{registrationMethod}(typeof(T))");
        if (resolved is null || !emitted.Add(resolved))
        {
            return;
        }

        _ = source.Append("        global::RPF.RuntimeTypeRegistry.").Append(registrationMethod).Append("(typeof(").Append(RuntimeTypeName(type)).Append("));\n");
    }

    /// <summary>Conservatively finds methods that may participate in convention lookup.</summary>
    /// <param name="type">The exact reflection type.</param>
    /// <returns>Whether a relevant instance or declared static method exists.</returns>
    private static bool HasSpecialConventionMethods(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IMethodSymbol method && IsSpecialConventionMethod(method, SymbolEqualityComparer.Default.Equals(current, type)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks a potential convention method without filtering its return type or generic arity.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="declared">Whether the method is declared on the exact type.</param>
    /// <returns>Whether reflection could consider the method.</returns>
    private static bool IsSpecialConventionMethod(IMethodSymbol method, bool declared) =>
        (method.Name.StartsWith("Reset", StringComparison.Ordinal) || method.Name.StartsWith("ShouldSerialize", StringComparison.Ordinal)) &&
        ((!method.IsStatic && method.Parameters.IsEmpty) || (method.IsStatic && declared && method.Parameters.Length == 1));

    /// <summary>Checks that the target registry supports the generated non-generic registration call.</summary>
    /// <param name="member">The registry member.</param>
    /// <param name="typeContract">The compilation's System.Type contract.</param>
    /// <returns>Whether the member can be called with one type argument.</returns>
    private static bool IsPublicMethodRegistration(ISymbol member, INamedTypeSymbol? typeContract) =>
        member is IMethodSymbol { IsStatic: true, ReturnsVoid: true, Arity: 0, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 } method &&
        method.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, typeContract);

    /// <summary>Identifies the relevant owners for a registration contract.</summary>
    /// <param name="owner">The candidate owner.</param>
    /// <param name="special">Whether fieldless dependency objects participate.</param>
    /// <returns>Whether the owner needs method metadata.</returns>
    private static bool IsMethodOwner(INamedTypeSymbol owner, bool special) => HasDependencyPropertyField(owner) || (special && IsDependencyObject(owner));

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
}
