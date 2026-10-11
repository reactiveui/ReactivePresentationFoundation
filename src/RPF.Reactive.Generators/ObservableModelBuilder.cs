// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Reactive.Generators;

/// <summary>Finds the public properties and events of the referenced WPF assemblies and writes their observables.</summary>
internal static class ObservableModelBuilder
{
    /// <summary>The suffix of a dependency property field.</summary>
    private const string PropertySuffix = "Property";

    /// <summary>The prefix of an attached event's add method.</summary>
    private const string AddPrefix = "Add";

    /// <summary>The prefix of an attached event's remove method.</summary>
    private const string RemovePrefix = "Remove";

    /// <summary>The suffix of an attached event's add and remove methods.</summary>
    private const string HandlerSuffix = "Handler";

    /// <summary>The prefix of an attached property's get method.</summary>
    private const string GetPrefix = "Get";

    /// <summary>The suffix of every generated file name.</summary>
    private const string FileSuffix = ".Observables.g.cs";

    /// <summary>The root namespace of RPF's own additions, which are not part of the WPF API.</summary>
    private const string ExcludedNamespace = "RPF";

    /// <summary>The name of the compilation that reads the references.</summary>
    private const string ProbeName = "RPF.Reactive.ObservedReferences";

    /// <summary>The number of parameters of an attached event's add and remove methods.</summary>
    private const int AttachedEventParameterCount = 2;

    /// <summary>Builds the generated files for a compilation.</summary>
    /// <param name="input">The references of the compilation and the names of the assemblies whose public API is observed, separated by semicolons.</param>
    /// <param name="cancellation">Cancels the work.</param>
    /// <returns>The generated files.</returns>
    internal static GeneratedSources Build((ReferenceSet References, string Assemblies) input, CancellationToken cancellation)
    {
        // A compilation of the references alone, with their public members only: the output does not depend on the project's source.
        var compilation = CSharpCompilation.Create(
            ProbeName,
            references: input.References.References,
            options: new(OutputKind.DynamicallyLinkedLibrary));
        var observed = ObservableMembersGenerator.SplitAssemblies(input.Assemblies);
        var dependencyObject = compilation.GetTypeByMetadataName("System.Windows.DependencyObject");
        var dependencyProperty = compilation.GetTypeByMetadataName("System.Windows.DependencyProperty");
        if (dependencyObject is null || dependencyProperty is null)
        {
            return new(ImmutableArray<GeneratedFile>.Empty);
        }

        var context = new BuildContext(compilation, dependencyObject, dependencyProperty);
        var owners = new SortedDictionary<string, List<OwnerModel>>(StringComparer.Ordinal);
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (!observed.Contains(assembly.Name))
            {
                continue;
            }

            foreach (var type in EnumerateTypes(assembly.GlobalNamespace))
            {
                cancellation.ThrowIfCancellationRequested();
                AddOwner(owners, context, type);
            }
        }

        var files = ImmutableArray.CreateBuilder<GeneratedFile>(owners.Count);
        foreach (var pair in owners)
        {
            files.Add(new(pair.Key + FileSuffix, ObservableSourceWriter.Write(pair.Key, pair.Value)));
        }

        return new(files.MoveToImmutable());
    }

    /// <summary>Describes the observables of a type and files them under its namespace.</summary>
    /// <param name="owners">The owners by namespace.</param>
    /// <param name="context">The well-known symbols.</param>
    /// <param name="type">The type.</param>
    private static void AddOwner(SortedDictionary<string, List<OwnerModel>> owners, BuildContext context, INamedTypeSymbol type)
    {
        if (!IsObservedType(type))
        {
            return;
        }

        var owner = new OwnerModel(type);
        var members = SortedMembers(type);
        AddProperties(owner, context, members);
        AddEvents(owner, members);
        AddAttachedEvents(owner, members);
        if (owner.IsEmpty)
        {
            return;
        }

        var key = type.ContainingNamespace.ToDisplayString();
        if (!owners.TryGetValue(key, out var list))
        {
            list = [];
            owners.Add(key, list);
        }

        list.Add(owner);
    }

    /// <summary>Lists the members a type declares, ordered by name so that the output is stable.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The members.</returns>
    private static List<ISymbol> SortedMembers(INamedTypeSymbol type)
    {
        var members = new List<ISymbol>(type.GetMembers());
        members.Sort(static (a, b) => string.CompareOrdinal(a.Name, b.Name));
        return members;
    }

    /// <summary>Gets whether a type is a public class, struct or interface of the WPF API, outside RPF's own namespaces.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether its members are observed.</returns>
    private static bool IsObservedType(INamedTypeSymbol type)
    {
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface) || !IsPublic(type))
        {
            return false;
        }

        var name = type.ContainingNamespace.ToDisplayString();
        return !type.ContainingNamespace.IsGlobalNamespace
            && name != ExcludedNamespace
            && !(name.Length > ExcludedNamespace.Length && name[ExcludedNamespace.Length] == '.' && name.StartsWith(ExcludedNamespace, StringComparison.Ordinal));
    }

    /// <summary>Gets whether a type and every type that contains it are public.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether the type is visible outside its assembly.</returns>
    private static bool IsPublic(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Lists every type of a namespace and its nested namespaces and types.</summary>
    /// <param name="root">The namespace.</param>
    /// <returns>The types.</returns>
    private static IEnumerable<INamedTypeSymbol> EnumerateTypes(INamespaceSymbol root)
    {
        var pending = new Stack<INamespaceOrTypeSymbol>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current is INamedTypeSymbol type)
            {
                yield return type;
            }

            foreach (var member in current.GetMembers())
            {
                if (member is INamespaceOrTypeSymbol nested)
                {
                    pending.Push(nested);
                }
            }
        }
    }

    /// <summary>Adds the observables of the dependency properties a type declares.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="context">The well-known symbols.</param>
    /// <param name="members">The members of the type.</param>
    private static void AddProperties(OwnerModel owner, BuildContext context, List<ISymbol> members)
    {
        var isDependencyObject = context.IsDependencyObject(owner.Type);
        foreach (var member in members)
        {
            if (member is not IFieldSymbol field || !context.IsPropertyField(field, PropertySuffix))
            {
                continue;
            }

            var name = field.Name.Substring(0, field.Name.Length - PropertySuffix.Length);
            var wrapper = isDependencyObject ? FindInstanceProperty(owner.Type, name) : null;
            var getter = FindAttachedGetter(owner.Type, GetPrefix + name);
            var obsolete = ObsoleteText.For(field, wrapper, getter);
            if (!obsolete.IsError)
            {
                AddProperty(owner, context, (name, field.Name, wrapper, getter), obsolete.Attribute);
            }
        }
    }

    /// <summary>Adds the instance and attached observables of one dependency property.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="context">The well-known symbols.</param>
    /// <param name="property">The property name, field name, instance accessor and attached getter.</param>
    /// <param name="obsolete">The obsolete attribute, or null.</param>
    private static void AddProperty(OwnerModel owner, BuildContext context, (string Name, string Field, IPropertySymbol? Wrapper, IMethodSymbol? Getter) property, string? obsolete)
    {
        if (property.Wrapper is not null)
        {
            owner.AddInstanceProperty(property.Name, property.Wrapper.Type, property.Field, obsolete);
        }

        if (property.Getter is not null)
        {
            owner.AddAttachedProperty(property.Name, property.Getter.ReturnType, context.TargetOf(property.Getter.Parameters[0].Type), property.Field, obsolete);
        }
        else if (property.Wrapper is null && context.IsDependencyObject(owner.Type))
        {
            owner.AddInstanceProperty(property.Name, context.Object, property.Field, obsolete);
        }
        else if (property.Wrapper is null)
        {
            owner.AddAttachedProperty(property.Name, context.Object, context.DependencyObject, property.Field, obsolete);
        }
    }

    /// <summary>Adds the observables of the instance and static events a class or interface declares, and of the static events a struct declares.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="members">The members of the type.</param>
    private static void AddEvents(OwnerModel owner, List<ISymbol> members)
    {
        foreach (var member in members)
        {
            if (member is not IEventSymbol { DeclaredAccessibility: Accessibility.Public } item || (!item.IsStatic && owner.Type.TypeKind == TypeKind.Struct))
            {
                continue;
            }

            var obsolete = ObsoleteText.For(item, null, null);
            if (!obsolete.IsError && HandlerShape.TryCreate(item.Type) is { } shape)
            {
                owner.AddEvent(item.Name, item.IsStatic, shape, obsolete.Attribute);
            }
        }
    }

    /// <summary>Adds the observables of the attached events a type declares with static add and remove handler methods.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="members">The members of the type.</param>
    private static void AddAttachedEvents(OwnerModel owner, List<ISymbol> members)
    {
        foreach (var member in members)
        {
            if (member is not IMethodSymbol add || !IsAttachedEventAdd(add))
            {
                continue;
            }

            var name = add.Name.Substring(AddPrefix.Length, add.Name.Length - AddPrefix.Length - HandlerSuffix.Length);
            var remove = FindMatchingRemove(owner.Type, RemovePrefix + name + HandlerSuffix, add);
            var obsolete = ObsoleteText.For(add, remove, null);
            if (remove is not null && !obsolete.IsError && HandlerShape.TryCreate(add.Parameters[1].Type) is { } shape)
            {
                owner.AddAttachedEvent(name, add.Parameters[0].Type, shape, obsolete.Attribute);
            }
        }
    }

    /// <summary>Gets whether a method is the public static add method of an attached event.</summary>
    /// <param name="method">The method.</param>
    /// <returns>Whether it adds a handler of an attached event.</returns>
    private static bool IsAttachedEventAdd(IMethodSymbol method) =>
        method is { IsStatic: true, DeclaredAccessibility: Accessibility.Public, ReturnsVoid: true, IsGenericMethod: false, Parameters.Length: AttachedEventParameterCount }
        && method.Parameters[0].RefKind == RefKind.None
        && method.Parameters[1].RefKind == RefKind.None
        && method.Name.Length > AddPrefix.Length + HandlerSuffix.Length
        && method.Name.StartsWith(AddPrefix, StringComparison.Ordinal)
        && method.Name.EndsWith(HandlerSuffix, StringComparison.Ordinal)
        && method.Parameters[1].Type.TypeKind == TypeKind.Delegate
        && method.Parameters[0].Type.IsReferenceType;

    /// <summary>Finds the remove method that takes the same parameters as an add method.</summary>
    /// <param name="type">The owner type.</param>
    /// <param name="name">The name of the remove method.</param>
    /// <param name="add">The add method.</param>
    /// <returns>The remove method, or null.</returns>
    private static IMethodSymbol? FindMatchingRemove(INamedTypeSymbol type, string name, IMethodSymbol add)
    {
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Parameters.Length: AttachedEventParameterCount } remove
                && SymbolEqualityComparer.Default.Equals(remove.Parameters[0].Type, add.Parameters[0].Type)
                && SymbolEqualityComparer.Default.Equals(remove.Parameters[1].Type, add.Parameters[1].Type))
            {
                return remove;
            }
        }

        return null;
    }

    /// <summary>Finds the public instance property that wraps a dependency property on a type or its base types.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property, or null.</returns>
    private static IPropertySymbol? FindInstanceProperty(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public } property)
                {
                    return property;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the public static get method of an attached property.</summary>
    /// <param name="type">The owner type.</param>
    /// <param name="name">The method name.</param>
    /// <returns>The method, or null.</returns>
    private static IMethodSymbol? FindAttachedGetter(INamedTypeSymbol type, string name)
    {
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, ReturnsVoid: false, IsGenericMethod: false, Parameters.Length: 1 } method
                && method.Parameters[0].RefKind == RefKind.None
                && method.ReturnType.TypeKind != TypeKind.Pointer)
            {
                return method;
            }
        }

        return null;
    }
}
