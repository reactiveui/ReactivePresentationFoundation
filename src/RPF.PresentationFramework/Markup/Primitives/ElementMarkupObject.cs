// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a live object and its serializable properties for XAML serialization.</summary>
internal sealed partial class ElementMarkupObject : MarkupObject
{
    /// <summary>The represented object.</summary>
    private readonly object _instance;

    /// <summary>The context that serializers of this object use.</summary>
    private IValueSerializerContext _context;

    /// <summary>The key of the object in the dictionary that contains it.</summary>
    private ElementKey _key;

    /// <summary>Initializes a new instance of the <see cref="ElementMarkupObject"/> class.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <param name="manager">The manager that supplies the writing mode.</param>
    internal ElementMarkupObject(object instance, XamlDesignerSerializationManager manager)
    {
        _instance = instance;
        Manager = manager;
    }

    /// <inheritdoc/>
    public override Type ObjectType => _instance.GetType();

    /// <inheritdoc/>
    public override object Instance => _instance;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => RPF.XamlWriterAttributeRegistry.GetAttributesForType(ObjectType);

    /// <summary>Gets the context that serializers of this object use.</summary>
    internal IValueSerializerContext Context => _context ??= new ElementObjectContext(this, null);

    /// <summary>Gets the manager that supplies the writing mode.</summary>
    internal XamlDesignerSerializationManager Manager { get; }

    /// <inheritdoc/>
    public override void AssignRootContext(IValueSerializerContext context) => _context = new ElementObjectContext(this, context);

    /// <summary>Sets the key the object is stored under in its dictionary.</summary>
    /// <param name="key">The key property.</param>
    internal void SetKey(ElementKey key) => _key = key;

    /// <inheritdoc/>
    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        var valueSerializer = MarkupSerializers.GetSerializerFor(ObjectType, Context);
        if (valueSerializer?.CanConvertToString(_instance, Context) == true)
        {
            yield return new ElementStringValueProperty(this);
            if (_key is not null)
            {
                yield return _key;
            }

            yield break;
        }

        // When this item is a markup extension written in attribute form, the properties that
        // are constructor arguments are returned as ElementConstructorArgument properties.
        HashSet<string> argumentNames = [];
        foreach (var argument in CreateConstructorArguments(mapToConstructorArgs, argumentNames))
        {
            yield return argument;
        }

        foreach (var property in CreateDescriptorProperties(argumentNames))
        {
            yield return property;
        }

        if (CreateItemsProperty() is { } items)
        {
            yield return items;
        }

        if (_key is null)
        {
            yield break;
        }

        yield return _key;
    }

    /// <summary>Gets a value indicating whether the value of a content property holds something to write.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is not null and not an empty collection.</returns>
    private static bool HasContent(object value)
    {
        if (value is null || value is ICollection { Count: < 1 })
        {
            return false;
        }

        return value is not IEnumerable enumerable || enumerable.GetEnumerator().MoveNext();
    }

    /// <summary>Gets a value indicating whether a property is already represented by a constructor argument.</summary>
    /// <param name="descriptor">The property descriptor.</param>
    /// <param name="constructorArguments">The names of the constructor arguments, or null.</param>
    /// <returns>True when the property is skipped.</returns>
    private static bool IsConstructorArgumentProperty(PropertyDescriptor descriptor, HashSet<string> constructorArguments) =>
        constructorArguments is not null &&
        descriptor.Attributes[typeof(ConstructorArgumentAttribute)] is ConstructorArgumentAttribute attribute &&
        constructorArguments.Contains(attribute.ArgumentName);

    /// <summary>Creates the properties for the arguments of the constructor of a markup extension.</summary>
    /// <param name="mapToConstructorArgs">Whether constructor arguments are returned as properties.</param>
    /// <param name="argumentNames">Receives the names of the parameters, so that the properties they stand for are not returned again.</param>
    /// <returns>The constructor arguments.</returns>
    private List<ElementConstructorArgument> CreateConstructorArguments(bool mapToConstructorArgs, HashSet<string> argumentNames)
    {
        var result = new List<ElementConstructorArgument>();
        if (!mapToConstructorArgs || _instance is not MarkupExtension || !TryGetConstructorInfoArguments(_instance, out var parameters, out var arguments))
        {
            return result;
        }

        var i = 0;
        foreach (var value in arguments)
        {
            _ = argumentNames.Add(parameters[i].Name);
            result.Add(new(value, parameters[i].ParameterType, this));
            i++;
        }

        return result;
    }

    /// <summary>Creates the properties for the serializable CLR properties of the instance.</summary>
    /// <param name="argumentNames">The names of the constructor arguments, or null.</param>
    /// <returns>The properties.</returns>
    private IEnumerable<MarkupProperty> CreateDescriptorProperties(HashSet<string> argumentNames)
    {
        foreach (PropertyDescriptor descriptor in RPF.RuntimeTypeRegistry.GetPropertiesForInstance(_instance))
        {
            if (IsSerializableProperty(descriptor) && !IsConstructorArgumentProperty(descriptor, argumentNames))
            {
                yield return new ElementProperty(this, descriptor);
            }
        }
    }

    /// <summary>Creates the property that holds the entries of a collection or dictionary instance.</summary>
    /// <returns>The property, or null when the instance is not a collection or is empty.</returns>
    private MarkupProperty CreateItemsProperty()
    {
        if (_instance is IDictionary dictionary)
        {
            return new ElementDictionaryItemsPseudoProperty(dictionary, typeof(IDictionary), this);
        }

        return _instance is IEnumerable enumerable && enumerable.GetEnumerator().MoveNext()
            ? new ElementItemsPseudoProperty(enumerable, typeof(IEnumerable), this)
            : null;
    }

    /// <summary>Gets a value indicating whether a property of the instance is written.</summary>
    /// <param name="descriptor">The property descriptor.</param>
    /// <returns>True when the property is serializable and has a value to write.</returns>
    private bool IsSerializableProperty(PropertyDescriptor descriptor)
    {
        var visibility = descriptor.SerializationVisibility;
        if (visibility == DesignerSerializationVisibility.Hidden ||
            (descriptor.IsReadOnly && visibility != DesignerSerializationVisibility.Content) ||
            !ShouldSerialize(descriptor, _instance, Manager))
        {
            return false;
        }

        // A content property has to hold something.
        return visibility != DesignerSerializationVisibility.Content || HasContent(descriptor.GetValue(_instance));
    }

    /// <summary>Detects whether the instance is constructed from constructor arguments, by converting it to an instance descriptor.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="parameters">The constructor parameters.</param>
    /// <param name="arguments">The constructor argument values.</param>
    /// <returns>True when the instance has constructor arguments.</returns>
    private bool TryGetConstructorInfoArguments(object instance, out ParameterInfo[] parameters, out ICollection arguments)
    {
        parameters = null;
        arguments = null;
        var converter = RPF.RuntimeTypeRegistry.GetConverterForInstance(instance);
        if (converter?.CanConvertTo(Context, typeof(InstanceDescriptor)) != true)
        {
            return false;
        }

        InstanceDescriptor instanceDescriptor;
        try
        {
            instanceDescriptor = converter.ConvertTo(Context, CultureInfo.InvariantCulture, instance, typeof(InstanceDescriptor)) as InstanceDescriptor;
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            // A converter that fails is ignored.
            return false;
        }

        if (instanceDescriptor?.MemberInfo is not ConstructorInfo constructor)
        {
            return false;
        }

        var constructorParameters = constructor.GetParameters();
        if (constructorParameters.Length != instanceDescriptor.Arguments.Count)
        {
            return false;
        }

        parameters = constructorParameters;
        arguments = instanceDescriptor.Arguments;
        return true;
    }
}
