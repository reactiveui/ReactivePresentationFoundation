// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Registers the XAML namespace declarations and type manifests of an assembly that maps XML namespaces.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The metadata name of the XML namespace definition attribute.</summary>
    private const string XmlnsDefinitionName = "System.Windows.Markup.XmlnsDefinitionAttribute";

    /// <summary>The metadata name of the preferred prefix attribute.</summary>
    private const string XmlnsPrefixName = "System.Windows.Markup.XmlnsPrefixAttribute";

    /// <summary>The metadata name of the namespace compatibility attribute.</summary>
    private const string XmlnsCompatibleWithName = "System.Windows.Markup.XmlnsCompatibleWithAttribute";

    /// <summary>The name of the named argument that moves a mapped CLR namespace to another assembly.</summary>
    private const string XmlnsAssemblyNameArgument = "AssemblyName";

    /// <summary>The number of constructor arguments of the namespace attributes and of the obsolete attribute that carries an error flag.</summary>
    private const int XmlnsArgumentCount = 2;

    /// <summary>The name of the attribute that forwards a type to another assembly.</summary>
    private const string TypeForwardedToName = "TypeForwardedToAttribute";

    /// <summary>Registers the pipeline that emits namespace registrations.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeXamlNamespaceRegistrations(in IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(context.CompilationProvider, static (output, compilation) => GenerateXamlNamespaceRegistrations(output, compilation));

    /// <summary>Emits a module initializer that registers the namespace declarations and the manifests of the mapped CLR namespaces.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    private static void GenerateXamlNamespaceRegistrations(in SourceProductionContext context, Compilation compilation)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.XamlSchemaTypeRegistry");
        var definition = compilation.GetTypeByMetadataName(XmlnsDefinitionName);
        if (registry is null || definition is null || !HasMethod(registry, "RegisterXmlnsAttributes"))
        {
            return;
        }

        var attributes = new List<string>();
        var clrNamespaces = new SortedSet<string>(StringComparer.Ordinal);
        var prefix = compilation.GetTypeByMetadataName(XmlnsPrefixName);
        var compatibility = compilation.GetTypeByMetadataName(XmlnsCompatibleWithName);
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            AddXmlnsAttribute(attribute, definition, prefix, compatibility, attributes, clrNamespaces);
        }

        if (attributes.Count == 0)
        {
            return;
        }

        var manifests = CollectNamespaceManifests(compilation, clrNamespaces);
        var className = new StringBuilder("RpfGeneratedXamlNamespaceRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        context.AddSource("RpfXamlNamespaceRegistrations.g.cs", SourceText.From(BuildXamlNamespaceSource(className.ToString(), attributes, clrNamespaces, manifests), Encoding.UTF8));
    }

    /// <summary>Checks whether a type has a public static method with the name.</summary>
    /// <param name="type">The type to search.</param>
    /// <param name="name">The method name.</param>
    /// <returns>Whether such a method exists.</returns>
    private static bool HasMethod(INamedTypeSymbol type, string name)
    {
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Records the creation expression of one assembly attribute when it declares a namespace mapping.</summary>
    /// <param name="attribute">The assembly attribute.</param>
    /// <param name="definition">The definition attribute type.</param>
    /// <param name="prefix">The prefix attribute type, or null.</param>
    /// <param name="compatibility">The compatibility attribute type, or null.</param>
    /// <param name="expressions">The creation expressions in declaration order.</param>
    /// <param name="clrNamespaces">The CLR namespaces the definitions map.</param>
    private static void AddXmlnsAttribute(
        AttributeData attribute,
        INamedTypeSymbol definition,
        INamedTypeSymbol? prefix,
        INamedTypeSymbol? compatibility,
        List<string> expressions,
        SortedSet<string> clrNamespaces)
    {
        var type = attribute.AttributeClass;
        if (type is null || attribute.ConstructorArguments.Length != XmlnsArgumentCount ||
            attribute.ConstructorArguments[0].Value is not string first || attribute.ConstructorArguments[1].Value is not string second)
        {
            return;
        }

        var isDefinition = SymbolEqualityComparer.Default.Equals(type, definition);
        if (!isDefinition && !SymbolEqualityComparer.Default.Equals(type, prefix) && !SymbolEqualityComparer.Default.Equals(type, compatibility))
        {
            return;
        }

        var expression = new StringBuilder("new ").Append(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .Append('(').Append(SymbolDisplay.FormatLiteral(first, true)).Append(", ").Append(SymbolDisplay.FormatLiteral(second, true)).Append(')');
        if (isDefinition)
        {
            _ = clrNamespaces.Add(second);
            AppendAssemblyName(expression, attribute);
        }

        expressions.Add(expression.ToString());
    }

    /// <summary>Appends the optional AssemblyName initializer of a definition attribute.</summary>
    /// <param name="expression">The creation expression being built.</param>
    /// <param name="attribute">The definition attribute.</param>
    private static void AppendAssemblyName(StringBuilder expression, AttributeData attribute)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == XmlnsAssemblyNameArgument && argument.Value.Value is string name)
            {
                _ = expression.Append(" { ").Append(XmlnsAssemblyNameArgument).Append(" = ").Append(SymbolDisplay.FormatLiteral(name, true)).Append(" }");
            }
        }
    }

    /// <summary>Collects the types of the assembly, and the types it forwards, for each mapped CLR namespace.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="clrNamespaces">The mapped CLR namespaces.</param>
    /// <returns>The typeof expressions for each namespace, in ordinal order.</returns>
    private static Dictionary<string, List<string>> CollectNamespaceManifests(Compilation compilation, SortedSet<string> clrNamespaces)
    {
        var manifests = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var name in clrNamespaces)
        {
            manifests.Add(name, []);
        }

        CollectDeclaredTypes(compilation.Assembly.GlobalNamespace, manifests);
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (attribute.AttributeClass?.Name == TypeForwardedToName && attribute.ConstructorArguments.Length == 1 &&
                attribute.ConstructorArguments[0].Value is INamedTypeSymbol forwarded && IsGloballyReachable(compilation, forwarded))
            {
                AddManifestType(forwarded, manifests);
            }
        }

        foreach (var types in manifests.Values)
        {
            types.Sort(StringComparer.Ordinal);
        }

        return manifests;
    }

    /// <summary>Checks whether generated code can name a type of another assembly, which an extern alias hides from the global namespace.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The type.</param>
    /// <returns>Whether the assembly of the type is referenced into the global namespace.</returns>
    private static bool IsGloballyReachable(Compilation compilation, INamedTypeSymbol type)
    {
        var aliases = compilation.GetMetadataReference(type.ContainingAssembly)?.Properties.Aliases ?? default;
        return aliases.IsDefaultOrEmpty || aliases.Contains("global");
    }

    /// <summary>Walks a namespace and adds the types of the mapped CLR namespaces.</summary>
    /// <param name="container">The namespace to walk.</param>
    /// <param name="manifests">The manifests being built.</param>
    private static void CollectDeclaredTypes(INamespaceSymbol container, Dictionary<string, List<string>> manifests)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamespaceSymbol child)
            {
                CollectDeclaredTypes(child, manifests);
            }
            else if (member is INamedTypeSymbol type)
            {
                AddManifestType(type, manifests);
            }
        }
    }

    /// <summary>Adds a type, and the nested types a generated class can name, to the manifest of its namespace.</summary>
    /// <param name="type">The type.</param>
    /// <param name="manifests">The manifests being built.</param>
    private static void AddManifestType(INamedTypeSymbol type, Dictionary<string, List<string>> manifests)
    {
        var clrNamespace = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();
        if (!manifests.TryGetValue(clrNamespace, out var types) || !CanNameInManifest(type))
        {
            return;
        }

        types.Add($"typeof({UnboundTypeName(type)})");
        if (type.IsGenericType)
        {
            return;
        }

        foreach (var nested in type.GetTypeMembers())
        {
            AddManifestType(nested, manifests);
        }
    }

    /// <summary>Checks whether generated code in the assembly can name the type and the schema may meet it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether the type belongs in the manifest.</returns>
    private static bool CanNameInManifest(INamedTypeSymbol type)
    {
        if (type.IsImplicitlyDeclared || type.TypeKind == TypeKind.Error || type.MetadataName.StartsWith("<", StringComparison.Ordinal) ||
            type.ContainingType is { IsGenericType: true })
        {
            return false;
        }

        var accessibility = type.DeclaredAccessibility;
        if (accessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
        {
            return false;
        }

        foreach (var attribute in type.GetAttributes())
        {
            if (IsUnnameableAttribute(attribute))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether an attribute makes generated code unable to name the type it decorates.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>True for an experimental type or one that is obsolete as an error.</returns>
    private static bool IsUnnameableAttribute(AttributeData attribute)
    {
        var name = attribute.AttributeClass?.Name;
        return name == "ExperimentalAttribute" ||
            (name == "ObsoleteAttribute" && attribute.ConstructorArguments.Length == XmlnsArgumentCount && attribute.ConstructorArguments[1].Value is true);
    }

    /// <summary>Formats the type as an unbound typeof operand.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The fully qualified name, with an unbound argument list for a generic type.</returns>
    private static string UnboundTypeName(INamedTypeSymbol type)
    {
        var name = type.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var open = name.IndexOf('<');
        return open < 0 ? name : new StringBuilder(name, 0, open, name.Length).Append('<').Append(',', type.Arity - 1).Append('>').ToString();
    }

    /// <summary>Builds the module initializer source.</summary>
    /// <param name="className">The generated class name.</param>
    /// <param name="attributes">The attribute creation expressions.</param>
    /// <param name="clrNamespaces">The mapped CLR namespaces in order.</param>
    /// <param name="manifests">The typeof expressions for each namespace.</param>
    /// <returns>The source text.</returns>
    private static string BuildXamlNamespaceSource(string className, List<string> attributes, SortedSet<string> clrNamespaces, Dictionary<string, List<string>> manifests)
    {
        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\n#pragma warning disable CS0612, CS0618\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        var assembly = typeof(").Append(className).Append(").Assembly;\n")
            .Append("        global::RPF.XamlSchemaTypeRegistry.RegisterXmlnsAttributes(\n            assembly");
        foreach (var attribute in attributes)
        {
            _ = source.Append(",\n            ").Append(attribute);
        }

        _ = source.Append(");\n");
        foreach (var name in clrNamespaces)
        {
            _ = source.Append("        global::RPF.XamlSchemaTypeRegistry.RegisterNamespace(\n            assembly,\n            ").Append(SymbolDisplay.FormatLiteral(name, true))
                .Append(",\n            static () => new global::System.Type[]\n            {\n");
            foreach (var type in manifests[name])
            {
                _ = source.Append("                ").Append(type).Append(",\n");
            }

            _ = source.Append("            });\n");
        }

        return source.Append("    }\n}\n").ToString();
    }
}
