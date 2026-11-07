// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Collections;
using System.Reflection;
using System.Windows.Markup;

namespace System.Xaml.Schema;

/// <summary>Provides construction, collection, and handler invocation for a XAML type.</summary>
public class XamlTypeInvoker
{
    /// <summary>Retains the singleton invoker for unknown types.</summary>
    private static readonly XamlTypeInvoker s_unknownInvoker = new();

    /// <summary>Retains the XAML type whose reflection protocol is consumed.</summary>
    private readonly XamlType _xamlType;

    /// <summary>Caches available Add overloads by allowed content type.</summary>
    private Dictionary<XamlType, MethodInfo> _addMethods;

    /// <summary>Initializes a new instance of the <see cref="XamlTypeInvoker"/> class.</summary>
    /// <param name="type">The XAML type to invoke.</param>
    public XamlTypeInvoker(XamlType type) => _xamlType = type ?? throw new ArgumentNullException(nameof(type));

    /// <summary>Initializes a new instance of the <see cref="XamlTypeInvoker"/> class.</summary>
    protected XamlTypeInvoker()
    {
    }

    /// <summary>Gets the invoker for an unknown type.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public static XamlTypeInvoker UnknownInvoker
    {
        get => s_unknownInvoker;
    }

    /// <summary>Gets the markup extension assignment handler.</summary>
    public EventHandler<XamlSetMarkupExtensionEventArgs> SetMarkupExtensionHandler => _xamlType?.SetMarkupExtensionHandler;

    /// <summary>Gets the type converter assignment handler.</summary>
    public EventHandler<XamlSetTypeConverterEventArgs> SetTypeConverterHandler => _xamlType?.SetTypeConverterHandler;

    /// <summary>Gets whether the invoker lacks an underlying CLR type.</summary>
    private bool IsUnknown => _xamlType is null || _xamlType.UnderlyingType is null;

    /// <summary>Adds an item to a collection.</summary>
    /// <param name="instance">The collection instance.</param>
    /// <param name="item">The item to add.</param>
    public virtual void AddToCollection(object instance, object item)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance is IList list)
        {
            _ = list.Add(item);
            return;
        }

        ThrowIfUnknown();
        if (!_xamlType.IsCollection)
        {
            throw new NotSupportedException("This operation is supported only on collections.");
        }

        var itemType = item is null ? _xamlType.ItemType : _xamlType.SchemaContext.GetXamlType(item.GetType());
        var method = GetAddMethod(itemType) ?? throw new XamlSchemaException($"No Add method found for '{_xamlType}' and '{itemType}'.");
        _ = method.Invoke(instance, [item]);
    }

    /// <summary>Adds an entry to a dictionary.</summary>
    /// <param name="instance">The dictionary instance.</param>
    /// <param name="key">The entry key.</param>
    /// <param name="item">The entry value.</param>
    public virtual void AddToDictionary(object instance, object key, object item)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance is IDictionary dictionary)
        {
            dictionary.Add(key, item);
            return;
        }

        ThrowIfUnknown();
        if (!_xamlType.IsDictionary)
        {
            throw new NotSupportedException("This operation is supported only on dictionaries.");
        }

        var itemType = item is null ? _xamlType.ItemType : _xamlType.SchemaContext.GetXamlType(item.GetType());
        var method = GetAddMethod(itemType) ?? throw new XamlSchemaException($"No Add method found for '{_xamlType}' and '{itemType}'.");
        _ = method.Invoke(instance, [key, item]);
    }

    /// <summary>Constructs an instance of the underlying type.</summary>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>The new instance.</returns>
    public virtual object CreateInstance(object[] arguments)
    {
        ThrowIfUnknown();
        return RPF.XamlSchemaMemberRegistry.CreateInstance(_xamlType.UnderlyingType, arguments);
    }

    /// <summary>Finds an Add method accepting the specified content.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>The Add method, or null when no compatible method exists.</returns>
    public virtual MethodInfo GetAddMethod(XamlType contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        if (IsUnknown || _xamlType.ItemType is null)
        {
            return null;
        }

        if (UsesDefaultAddMethod(contentType))
        {
            return _xamlType.AddMethod;
        }

        if (!_xamlType.IsCollection)
        {
            return null;
        }

        _addMethods ??= CreateAddMethods();

        if (_addMethods.TryGetValue(contentType, out var addMethod))
        {
            return addMethod;
        }

        foreach (var pair in _addMethods)
        {
            if (contentType.CanAssignTo(pair.Key))
            {
                return pair.Value;
            }
        }

        return null;
    }

    /// <summary>Gets the method used to enumerate collection items.</summary>
    /// <returns>The enumeration method, or null for an unknown type.</returns>
    public virtual MethodInfo GetEnumeratorMethod() => IsUnknown ? null : _xamlType.EnumeratorMethod;

    /// <summary>Enumerates the items in a collection or dictionary.</summary>
    /// <param name="instance">The collection or dictionary instance.</param>
    /// <returns>The item enumerator.</returns>
    public virtual IEnumerator GetItems(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance is IEnumerable enumerable)
        {
            return enumerable.GetEnumerator();
        }

        ThrowIfUnknown();
        if (!_xamlType.IsCollection && !_xamlType.IsDictionary)
        {
            throw new NotSupportedException("This operation is supported only on collections and dictionaries.");
        }

        return (IEnumerator)GetEnumeratorMethod().Invoke(instance, []);
    }

    /// <summary>Determines whether the primary Add method accepts the content type.</summary>
    /// <param name="contentType">The content type being added.</param>
    /// <returns>Whether the primary method can be used without an overload search.</returns>
    private bool UsesDefaultAddMethod(XamlType contentType) => contentType == _xamlType.ItemType || (_xamlType.AllowedContentTypes.Count == 1 && contentType.CanAssignTo(_xamlType.ItemType));

    /// <summary>Builds the overload map after all reflection lookups succeed.</summary>
    /// <returns>The complete map of allowed content types to Add methods.</returns>
    private Dictionary<XamlType, MethodInfo> CreateAddMethods()
    {
        var methods = new Dictionary<XamlType, MethodInfo> { [_xamlType.ItemType] = _xamlType.AddMethod };
        foreach (var allowedType in _xamlType.AllowedContentTypes)
        {
            var method = XamlTypeCollectionReflector.FindAddMethod(_xamlType.UnderlyingType, allowedType.UnderlyingType);
            if (method is not null)
            {
                _ = methods.TryAdd(allowedType, method);
            }
        }

        return methods;
    }

    /// <summary>Rejects operations that require a known underlying CLR type.</summary>
    private void ThrowIfUnknown()
    {
        if (!IsUnknown)
        {
            return;
        }

        throw new NotSupportedException("This operation is not supported on unknown types.");
    }
}
