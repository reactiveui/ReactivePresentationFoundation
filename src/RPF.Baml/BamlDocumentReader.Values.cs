// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Data;

namespace RPF.Baml;

/// <summary>Assigns object values and the optimized records used by compiled templates.</summary>
internal sealed partial class BamlDocumentReader
{
    /// <summary>Identifies the optimized TemplateBinding extension in the BAML protocol.</summary>
    private const short TemplateBindingExtensionId = 634;

    /// <summary>Resolves a public runtime property with an explicit unsupported diagnostic.</summary>
    /// <param name="type">The receiving runtime type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The resolved property.</returns>
    private static PropertyInfo Property(Type type, string name) => type.GetProperty(name)
        ?? throw new NotSupportedException($"BAML property {type.FullName}.{name} is not available.");

    /// <summary>Resolves the actual dependency property field, including inherited owners.</summary>
    /// <param name="type">The receiving runtime type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The dependency property.</returns>
    private static DependencyProperty DependencyPropertyFor(Type type, string name) =>
        type.GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) as DependencyProperty
        ?? throw new NotSupportedException($"BAML dependency property {type.FullName}.{name} is not available.");

    /// <summary>Converts text using the property's runtime type before assigning it.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="name">The property name.</param>
    /// <param name="text">The serialized text.</param>
    private static void SetText(ElementFrame target, string name, string text)
    {
        var property = Property(target.RuntimeType, name);
        var value = property.PropertyType == typeof(string) || property.PropertyType == typeof(object)
            ? text
            : TypeDescriptor.GetConverter(property.PropertyType).ConvertFromInvariantString(text);
        Assign(target, name, value);
    }

    /// <summary>Sets the uid of an element that has one; the directive is ignored on an element whose type has no uid.</summary>
    /// <param name="target">The element that the directive belongs to.</param>
    /// <param name="uid">The uid.</param>
    private static void AssignUid(ElementFrame target, string uid)
    {
        if (target.RuntimeType.GetProperty(nameof(UIElement.Uid))?.PropertyType == typeof(string))
        {
            Assign(target, nameof(UIElement.Uid), uid);
        }
    }

    /// <summary>Assigns bindings as expressions and retains template values in their definitions.</summary>
    /// <param name="target">The receiving scope.</param>
    /// <param name="name">The receiving property.</param>
    /// <param name="value">The decoded value.</param>
    private static void Assign(ElementFrame target, string name, object? value)
    {
        if (target.Value is FrameworkElementFactory factory)
        {
            if (name == "Name" && value is string identifier)
            {
                factory.Name = identifier;
            }
            else
            {
                factory.SetValue(DependencyPropertyFor(target.RuntimeType, name), value!);
            }
        }
        else if (value is BindingBase binding && target.Value is DependencyObject dependencyObject)
        {
            _ = BindingOperations.SetBinding(dependencyObject, DependencyPropertyFor(target.RuntimeType, name), binding);
        }
        else
        {
            Property(target.RuntimeType, name).SetValue(target.Value, value);
        }
    }

    /// <summary>Reads the canonical four-byte property and type identifier pair.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadTypeReference()
    {
        var name = Attribute(_reader.ReadInt16());
        var type = ResolveType(_reader.ReadInt16());
        Assign(CurrentElement(), name, type);
        return true;
    }

    /// <summary>Decodes the canonical six-byte optimized TemplateBinding record.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadExtension()
    {
        var name = Attribute(_reader.ReadInt16());
        var extension = _reader.ReadInt16();
        var valueId = _reader.ReadInt16();
        if (extension != TemplateBindingExtensionId || CurrentElement().Value is not FrameworkElementFactory)
        {
            throw new NotSupportedException($"BAML optimized markup extension {extension} is not supported in this scope.");
        }

        var sourceOwner = AttributeOwner(valueId);
        var sourceProperty = DependencyPropertyFor(sourceOwner, Attribute(valueId));
        Assign(CurrentElement(), name, new CompiledTemplateBinding(sourceProperty));
        return true;
    }

    /// <summary>Resolves the declaring owner retained by an attribute identifier.</summary>
    /// <param name="id">The attribute identifier.</param>
    /// <returns>The declaring runtime type.</returns>
    private Type AttributeOwner(short id)
    {
        if (id >= 0)
        {
            return _attributeOwners.TryGetValue(id, out var owner)
                ? ResolveType(owner)
                : throw new InvalidDataException($"Undefined BAML property identifier {id}.");
        }

        _ = Attribute(id);
        var known = BamlKnownProperties.GetName(-id);
        var ownerName = known[..known.IndexOf('_', StringComparison.Ordinal)];
        return FindRuntimeType($"System.Windows.Controls.{ownerName}")
            ?? FindRuntimeType($"System.Windows.{ownerName}")
            ?? throw new NotSupportedException($"BAML property owner {ownerName} is not available.");
    }

    /// <summary>Defers compiled TemplateBinding attachment until its actual template instance exists.</summary>
    /// <remarks>Builds the source path from the dependency property itself to preserve its exact owner identity,
    /// including attached and parameterized dependency properties.</remarks>
    /// <param name="sourceProperty">The templated parent's source property.</param>
    private sealed class CompiledTemplateBinding(DependencyProperty sourceProperty) : MarkupExtension
    {
        /// <summary>Attaches at the template value layer through the runtime's compiler-facing API.</summary>
        /// <param name="serviceProvider">The factory's actual instance and property services.</param>
        /// <returns>The installed expression, accepted by the factory's subsequent SetValue call.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (serviceProvider.GetService(typeof(IProvideValueTarget)) is not IProvideValueTarget
                { TargetObject: FrameworkElement target, TargetProperty: DependencyProperty property })
            {
                throw new NotSupportedException("Compiled BAML TemplateBinding requires a framework element dependency-property target.");
            }

            return target.SetTemplateBinding(
                property,
                new()
                {
                    Path = new(sourceProperty),
                    RelativeSource = RelativeSource.TemplatedParent,
                    Mode = BindingMode.OneWay,
                },
                true);
        }
    }
}
