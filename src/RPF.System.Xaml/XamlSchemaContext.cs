// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Xaml.Schema;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Resolves CLR types and XAML language metadata within an assembly scope.</summary>
public partial class XamlSchemaContext
{
    /// <summary>The immutable explicit assembly scope.</summary>
    private readonly ReadOnlyCollection<Assembly> _referenceAssemblies;

    /// <summary>The immutable settings snapshot.</summary>
    private readonly XamlSchemaContextSettings _settings;

    /// <summary>The context-local CLR type descriptor cache.</summary>
    private readonly ConcurrentDictionary<Type, XamlType> _types = new(ReferenceEqualityComparer.Instance);

    /// <summary>The context-local converter descriptor cache.</summary>
    private readonly ConcurrentDictionary<(object Converter, object Target, Type Base), object> _converters = new();

    /// <summary>The positive namespace compatibility cache.</summary>
    private readonly ConcurrentDictionary<string, string> _compatibleNamespaces = new(StringComparer.Ordinal);

    /// <summary>The context-local member descriptor cache.</summary>
    private readonly ConcurrentDictionary<(object First, object Second), XamlMember> _members = new();

    /// <summary>The reference-identity tokens for reflected members and converter inputs.</summary>
    private readonly ConditionalWeakTable<object, object> _referenceIdentities = new();

    /// <summary>The token used for an absent member accessor or converter input.</summary>
    private readonly object _nullReferenceIdentity = new();

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContext"/> class.</summary>
    public XamlSchemaContext()
        : this(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContext"/> class.</summary>
    /// <param name="settings">The settings to snapshot.</param>
    public XamlSchemaContext(XamlSchemaContextSettings settings)
        : this(null, settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContext"/> class.</summary>
    /// <param name="referenceAssemblies">The assemblies to snapshot, or null to use loaded assemblies.</param>
    public XamlSchemaContext(IEnumerable<Assembly> referenceAssemblies)
        : this(referenceAssemblies, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaContext"/> class.</summary>
    /// <param name="referenceAssemblies">The assemblies to snapshot, or null to use loaded assemblies.</param>
    /// <param name="settings">The settings to snapshot.</param>
    public XamlSchemaContext(IEnumerable<Assembly> referenceAssemblies, XamlSchemaContextSettings settings)
    {
        _referenceAssemblies = referenceAssemblies is null ? null : new List<Assembly>(referenceAssemblies).AsReadOnly();
        _settings = new(settings);
    }

    /// <summary>Finalizes an instance of the <see cref="XamlSchemaContext"/> class.</summary>
    [SuppressMessage("Performance", "PSH1002", Justification = "The canonical schema context declares a protected virtual finalizer.")]
    ~XamlSchemaContext()
    {
    }

    /// <summary>Gets a value indicating whether generated CLR namespace URIs use full assembly identities.</summary>
    public bool FullyQualifyAssemblyNamesInClrNamespaces => _settings.FullyQualifyAssemblyNamesInClrNamespaces;

    /// <summary>Gets a value indicating whether markup extensions may have constructors with the same arity.</summary>
    public bool SupportMarkupExtensionsWithDuplicateArity => _settings.SupportMarkupExtensionsWithDuplicateArity;

    /// <summary>Gets the immutable reference assembly snapshot, or null for a dynamic assembly scope.</summary>
    public IList<Assembly> ReferenceAssemblies => _referenceAssemblies;

    /// <summary>Gets the descriptor for a CLR type.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The context's cached descriptor.</returns>
    public virtual XamlType GetXamlType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _types.GetOrAdd(type, static (t, context) => new(XamlLanguage.TypeAlias(t), t, context, null), this);
    }

    /// <summary>Resolves a XAML type name and its recursive type arguments.</summary>
    /// <param name="xamlTypeName">The qualified name.</param>
    /// <returns>The resolved descriptor, or null.</returns>
    public XamlType GetXamlType(XamlTypeName xamlTypeName)
    {
        ArgumentNullException.ThrowIfNull(xamlTypeName);
        if (xamlTypeName.Name is null || xamlTypeName.Namespace is null)
        {
            throw new ArgumentException("The XAML type name must specify a namespace and name.", nameof(xamlTypeName));
        }

        XamlType[] arguments = null;
        if (xamlTypeName.TypeArguments.Count > 0)
        {
            arguments = new XamlType[xamlTypeName.TypeArguments.Count];
            for (int i = 0; i < arguments.Length; i++)
            {
                var argument = xamlTypeName.TypeArguments[i] ?? throw new ArgumentException("Type arguments cannot contain null.");
                arguments[i] = GetXamlType(argument);
                if (arguments[i] is null)
                {
                    return null;
                }
            }
        }

        return GetXamlType(xamlTypeName.Namespace, xamlTypeName.Name, arguments);
    }

    /// <summary>Gets a directive in a supported language namespace.</summary>
    /// <param name="xamlNamespace">The namespace URI.</param>
    /// <param name="name">The directive name.</param>
    /// <returns>The directive, or null.</returns>
    public virtual XamlDirective GetXamlDirective(string xamlNamespace, string name)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);
        ArgumentNullException.ThrowIfNull(name);
        return XamlLanguage.LookupDirective(xamlNamespace, name);
    }

    /// <summary>Gets the context's descriptor for a reflected property.</summary>
    /// <param name="property">The reflected property.</param>
    /// <returns>The shared property descriptor.</returns>
    internal XamlMember GetProperty(PropertyInfo property)
    {
        var key = (GetReferenceIdentity(property), _nullReferenceIdentity);
        return _members.GetOrAdd(key, static (_, state) => new(state.Property, state.Context), (Property: property, Context: this));
    }

    /// <summary>Gets the context's descriptor for a reflected event.</summary>
    /// <param name="eventInfo">The reflected event.</param>
    /// <returns>The shared event descriptor.</returns>
    internal XamlMember GetEvent(EventInfo eventInfo)
    {
        var key = (GetReferenceIdentity(eventInfo), _nullReferenceIdentity);
        return _members.GetOrAdd(key, static (_, state) => new(state.Event, state.Context), (Event: eventInfo, Context: this));
    }

    /// <summary>Gets the context's descriptor for an attached property.</summary>
    /// <param name="name">The attached property name.</param>
    /// <param name="getter">The optional getter.</param>
    /// <param name="setter">The optional setter.</param>
    /// <returns>The shared attached property descriptor.</returns>
    internal XamlMember GetAttachableProperty(string name, MethodInfo getter, MethodInfo setter)
    {
        var key = (GetReferenceIdentity(getter), GetReferenceIdentity(setter));
        return _members.GetOrAdd(
            key,
            static (_, state) => new(state.Name, state.Getter, state.Setter, state.Context),
            (Name: name, Getter: getter, Setter: setter, Context: this));
    }

    /// <summary>Gets the context's descriptor for an attached event.</summary>
    /// <param name="name">The attached event name.</param>
    /// <param name="adder">The event adder.</param>
    /// <returns>The shared attached event descriptor.</returns>
    internal XamlMember GetAttachableEvent(string name, MethodInfo adder)
    {
        var key = (GetReferenceIdentity(adder), _nullReferenceIdentity);
        return _members.GetOrAdd(key, static (_, state) => new(state.Name, state.Adder, state.Context), (Name: name, Adder: adder, Context: this));
    }

    /// <summary>Resolves a qualified type name using this context's assembly scope.</summary>
    /// <param name="xamlNamespace">The namespace URI.</param>
    /// <param name="name">The type name.</param>
    /// <param name="typeArguments">The generic arguments.</param>
    /// <returns>The resolved descriptor, or null.</returns>
    protected internal virtual XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);
        ArgumentNullException.ThrowIfNull(name);
        Type[] arguments = GetUnderlyingArguments(typeArguments);
        if (arguments is null)
        {
            return null;
        }

        if (arguments.Length == 0)
        {
            XamlType languageType = XamlLanguage.LookupXamlType(xamlNamespace, name);
            if (languageType is not null)
            {
                return FullyQualifyAssemblyNamesInClrNamespaces ? GetXamlType(languageType.UnderlyingType) : languageType;
            }
        }

        var bindings = new List<(Assembly Assembly, string ClrNamespace)>();
        foreach (var binding in GetNamespaceBindings(xamlNamespace))
        {
            bindings.Add(binding);
            Type type = ResolveType(binding.Assembly, binding.ClrNamespace, name, arguments, extensionFallback: false);
            if (type is not null)
            {
                return GetXamlType(type);
            }
        }

        if (bindings.Count == 0)
        {
            ThrowIfNotRegistered(xamlNamespace);
        }

        if (name.Contains('['))
        {
            return null;
        }

        foreach (var binding in bindings)
        {
            Type type = ResolveType(binding.Assembly, binding.ClrNamespace, name, arguments, extensionFallback: true);
            if (type is not null)
            {
                return GetXamlType(type);
            }
        }

        return null;
    }

    /// <summary>Gets a shared converter descriptor.</summary>
    /// <typeparam name="TConverterBase">The converter base class.</typeparam>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="targetType">The target descriptor.</param>
    /// <returns>The cached converter descriptor.</returns>
    [SuppressMessage("Style", "SST2307", Justification = "The canonical shared converter factory specifies its converter base as a generic argument.")]
    protected internal XamlValueConverter<TConverterBase> GetValueConverter<TConverterBase>(Type converterType, XamlType targetType)
        where TConverterBase : class
    {
        var key = (GetReferenceIdentity(converterType), GetReferenceIdentity(targetType), typeof(TConverterBase));
        return (XamlValueConverter<TConverterBase>)_converters.GetOrAdd(
            key,
            static (_, state) => new XamlValueConverter<TConverterBase>(state.Converter, state.Target),
            (Converter: converterType, Target: targetType));
    }

    /// <summary>Resolves an assembly identity within this context's scope.</summary>
    /// <param name="assemblyName">The requested identity.</param>
    /// <returns>The assembly, or null.</returns>
    protected internal virtual Assembly OnAssemblyResolve(string assemblyName)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            return null;
        }

        var requested = new AssemblyName(assemblyName!);
        foreach (Assembly assembly in GetAssemblies())
        {
            if (Matches(assembly.GetName(), requested))
            {
                return assembly;
            }
        }

        if (_referenceAssemblies is not null || !RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled)
        {
            return null;
        }

        try
        {
            return Assembly.Load(requested);
        }
        catch (Exception ex) when (ex is System.IO.FileNotFoundException or System.IO.FileLoadException or BadImageFormatException)
        {
            try
            {
                var shortName = new AssemblyName(requested.Name!);
                shortName.SetPublicKeyToken(requested.GetPublicKeyToken());
                return Assembly.Load(shortName);
            }
            catch (Exception fallback) when (fallback is System.IO.FileNotFoundException or System.IO.FileLoadException or BadImageFormatException)
            {
                return null;
            }
        }
    }

    /// <summary>Converts known XAML type arguments to CLR types.</summary>
    /// <param name="arguments">The optional XAML arguments.</param>
    /// <returns>The CLR arguments, or null when any argument is unknown.</returns>
    [SuppressMessage("Style", "SST2306", Justification = "Null distinguishes an unresolved generic argument from a valid zero-argument type.")]
    private static Type[] GetUnderlyingArguments(XamlType[] arguments)
    {
        if (arguments is null)
        {
            return Type.EmptyTypes;
        }

        var result = new Type[arguments.Length];
        for (int i = 0; i < result.Length; i++)
        {
            var argument = arguments[i] ?? throw new ArgumentException("Type arguments cannot contain null.");
            result[i] = argument.UnderlyingType;
            if (result[i] is null)
            {
                return null;
            }
        }

        return result;
    }

    /// <summary>Compares an assembly identity against the requested identity components.</summary>
    /// <param name="actual">The actual assembly identity.</param>
    /// <param name="requested">The requested identity.</param>
    /// <returns>Whether the actual identity satisfies the request.</returns>
    private static bool Matches(AssemblyName actual, AssemblyName requested)
    {
        return string.Equals(actual.Name, requested.Name, StringComparison.Ordinal)
            && requested.Version?.Equals(actual.Version) != false
            && requested.CultureInfo?.Equals(actual.CultureInfo) != false
            && (requested.GetPublicKeyToken() is not byte[] token || CryptographicOperations.FixedTimeEquals(token, actual.GetPublicKeyToken()));
    }

    /// <summary>Gets the current assembly scope.</summary>
    /// <returns>The explicit snapshot or currently loaded assemblies.</returns>
    private IEnumerable<Assembly> GetAssemblies()
    {
        if (_referenceAssemblies is not null)
        {
            return _referenceAssemblies;
        }

        return RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled ? AppDomain.CurrentDomain.GetAssemblies() : RPF.XamlSchemaTypeRegistry.GetRegisteredAssemblies();
    }

    /// <summary>Gets a reference-identity token for a member or converter input.</summary>
    /// <param name="value">The input object, or null.</param>
    /// <returns>The stable context-local reference identity token.</returns>
    private object GetReferenceIdentity(object value) => value is null ? _nullReferenceIdentity : _referenceIdentities.GetValue(value, static _ => new());
}
