// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Xaml.Compiler;

/// <summary>Provides compile-time symbols without loading application assemblies.</summary>
internal sealed class CompiledBindingSemantics
{
    /// <summary>The source assembly symbol context.</summary>
    private readonly Lazy<CSharpCompilation> _compilation;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingSemantics"/> class.</summary>
    /// <param name="compilation">The source compilation.</param>
    internal CompiledBindingSemantics(CSharpCompilation compilation) => _compilation = new(() => compilation);

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingSemantics"/> class.</summary>
    /// <param name="compilation">The deferred source compilation.</param>
    private CompiledBindingSemantics(Lazy<CSharpCompilation> compilation) => _compilation = compilation;

    /// <summary>Loads the SDK's authoritative compile and reference items.</summary>
    /// <param name="manifest">The SDK input manifest.</param>
    /// <param name="assemblyName">The source assembly identity.</param>
    /// <returns>The optional semantic context.</returns>
    internal static CompiledBindingSemantics? Load(string? manifest, string assemblyName) =>
        manifest is null ? null : new(new Lazy<CSharpCompilation>(() => CreateCompilation(manifest, assemblyName)));

    /// <summary>Checks the canonical dependency-object base contract.</summary>
    /// <param name="type">The source owner type.</param>
    /// <returns>Whether dependency-property observation is supported.</returns>
    internal static bool IsDependencyObject(ITypeSymbol type) => DerivesFrom(type, "System.Windows.DependencyObject");

    /// <summary>Checks whether the target supports compiled binding expressions.</summary>
    /// <param name="type">The target type.</param>
    /// <returns>Whether the target is a framework element.</returns>
    internal static bool IsFrameworkElement(ITypeSymbol type) => DerivesFrom(type, "System.Windows.FrameworkElement");

    /// <summary>Checks whether the object provides a resource and data-context scope.</summary>
    /// <param name="type">The target type.</param>
    /// <returns>Whether the target is a framework content element.</returns>
    internal static bool IsFrameworkContentElement(ITypeSymbol type) => DerivesFrom(type, "System.Windows.FrameworkContentElement");

    /// <summary>Resolves a fully qualified type.</summary>
    /// <param name="name">The C# type name.</param>
    /// <returns>The matching symbol.</returns>
    internal INamedTypeSymbol? FindType(string name) => _compilation.Value.GetTypeByMetadataName(name.Replace("global::", string.Empty, StringComparison.Ordinal));

    /// <summary>Checks generated-code accessibility.</summary>
    /// <param name="symbol">The referenced symbol.</param>
    /// <returns>Whether the source assembly can access the symbol.</returns>
    internal bool Accessible(ISymbol symbol) => _compilation.Value.IsSymbolAccessibleWithin(symbol, _compilation.Value.Assembly);

    /// <summary>Checks whether a constructed object can be assigned to a property.</summary>
    /// <param name="source">The constructed type.</param>
    /// <param name="target">The receiving property type.</param>
    /// <returns>Whether C# permits an implicit conversion.</returns>
    internal bool Assignable(ITypeSymbol source, ITypeSymbol target) => _compilation.Value.ClassifyConversion(source, target).IsImplicit;

    /// <summary>Resolves a readable instance member.</summary>
    /// <param name="type">The owning type.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The matching symbol.</returns>
    internal ISymbol? Member(ITypeSymbol type, string name)
    {
        foreach (var current in CandidateTypes(type))
        {
            foreach (var member in current.GetMembers(name))
            {
                if (!member.IsStatic && Accessible(member) && member is IPropertySymbol or IFieldSymbol)
                {
                    return member;
                }
            }
        }

        return null;
    }

    /// <summary>Resolves a readable single-argument indexer without invoking reflection.</summary>
    /// <param name="type">The owner type.</param>
    /// <param name="argument">The constant argument type.</param>
    /// <returns>The accessible indexer.</returns>
    internal IPropertySymbol? Indexer(ITypeSymbol type, SpecialType argument)
    {
        foreach (var current in CandidateTypes(type))
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IPropertySymbol { IsIndexer: true, Parameters.Length: 1, GetMethod: { } getter } property &&
                    property.Parameters[0].Type.SpecialType == argument && Accessible(getter))
                {
                    return property;
                }
            }
        }

        return null;
    }

    /// <summary>Resolves an accessible dependency-property identity.</summary>
    /// <param name="type">The owning type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The matching field.</returns>
    internal IFieldSymbol? DependencyProperty(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers($"{name}Property"))
            {
                if (member is IFieldSymbol { IsStatic: true } field && Accessible(field) && field.Type.ToDisplayString() == "System.Windows.DependencyProperty")
                {
                    return field;
                }
            }
        }

        return null;
    }

    /// <summary>Parses source and reference files only for projects using compiled bindings.</summary>
    /// <param name="manifest">The authoritative SDK input manifest.</param>
    /// <param name="assemblyName">The source assembly identity.</param>
    /// <returns>The C# symbol compilation.</returns>
    private static CSharpCompilation CreateCompilation(string manifest, string assemblyName)
    {
        const int PrefixLength = 2;
        var lines = File.ReadAllLines(manifest);
        var defines = new List<string>();
        foreach (var line in lines)
        {
            if (line.StartsWith("D|", StringComparison.Ordinal))
            {
                defines.AddRange(line[PrefixLength..].Split(';', StringSplitOptions.RemoveEmptyEntries));
            }
        }

        var options = new CSharpParseOptions(Language(lines), preprocessorSymbols: defines);
        var sources = new List<SyntaxTree>();
        var references = new List<MetadataReference>();
        foreach (var line in lines)
        {
            if (line.StartsWith("S|", StringComparison.Ordinal))
            {
                sources.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(line[PrefixLength..]), options, line[PrefixLength..]));
            }
            else if (line.StartsWith("R|", StringComparison.Ordinal))
            {
                references.Add(MetadataReference.CreateFromFile(line[PrefixLength..]));
            }
        }

        return CSharpCompilation.Create(
            assemblyName,
            sources,
            references,
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: Nullable(lines)));
    }

    /// <summary>Includes inherited interfaces only when C# exposes them on an interface receiver.</summary>
    /// <param name="type">The receiver type.</param>
    /// <returns>The types participating in member lookup.</returns>
    private static IEnumerable<INamedTypeSymbol> CandidateTypes(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            yield return current;
        }

        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } contract)
        {
            yield break;
        }

        foreach (var inherited in contract.AllInterfaces)
        {
            yield return inherited;
        }
    }

    /// <summary>Checks a canonical framework base contract.</summary>
    /// <param name="type">The checked type.</param>
    /// <param name="baseName">The expected base type name.</param>
    /// <returns>Whether the type derives from that contract.</returns>
    private static bool DerivesFrom(ITypeSymbol type, string baseName)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == baseName)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the application's selected C# language version.</summary>
    /// <param name="lines">The SDK manifest lines.</param>
    /// <returns>The selected language version.</returns>
    private static LanguageVersion Language(string[] lines)
    {
        const string Prefix = "L|";
        foreach (var line in lines)
        {
            if (line.StartsWith(Prefix, StringComparison.Ordinal) && LanguageVersionFacts.TryParse(line[Prefix.Length..], out var version))
            {
                return version;
            }
        }

        return LanguageVersion.Preview;
    }

    /// <summary>Reads the application's nullable annotation context.</summary>
    /// <param name="lines">The SDK manifest lines.</param>
    /// <returns>The selected nullable context.</returns>
    private static NullableContextOptions Nullable(string[] lines)
    {
        const string Prefix = "N|";
        foreach (var line in lines)
        {
            if (line.StartsWith(Prefix, StringComparison.Ordinal) && Enum.TryParse<NullableContextOptions>(line[Prefix.Length..], true, out var value))
            {
                return value;
            }
        }

        return NullableContextOptions.Enable;
    }
}
