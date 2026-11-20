// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;
using System.Globalization;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a CLR property or dependency property of a live object.</summary>
internal sealed class ElementProperty : ElementObjectPropertyBase
{
    /// <summary>The name of the template content property.</summary>
    private const string TemplateName = "Template";

    /// <summary>The name of the visual tree property.</summary>
    private const string VisualTreeName = "VisualTree";

    /// <summary>Registers the built-in resource expression only when registered discovery is used.</summary>
    private static readonly Lazy<bool> ResourceExpressionRegistration = new(RegisterResourceExpression);

    /// <summary>Registers the built-in binding expression only when registered discovery is used.</summary>
    private static readonly Lazy<bool> BindingExpressionRegistration = new(RegisterBindingExpression);

    /// <summary>Registers the built-in multi-binding expression for registered discovery.</summary>
    private static readonly Lazy<bool> MultiBindingExpressionRegistration = new(RegisterMultiBindingExpression);

    /// <summary>Registers the built-in priority-binding expression for registered discovery.</summary>
    private static readonly Lazy<bool> PriorityBindingExpressionRegistration = new(RegisterPriorityBindingExpression);

    /// <summary>Registers the built-in template-binding expression for registered discovery.</summary>
    private static readonly Lazy<bool> TemplateBindingExpressionRegistration = new(RegisterTemplateBindingExpression);

    /// <summary>The descriptor of the property.</summary>
    private readonly PropertyDescriptor _descriptor;

    /// <summary>Whether the dependency property has been looked up.</summary>
    private bool _isDependencyPropertyCached;

    /// <summary>The dependency property of the descriptor, or null.</summary>
    private DependencyProperty _dependencyProperty;

    /// <summary>Whether the dependency property is an attached property.</summary>
    private bool _isAttached;

    /// <summary>Initializes a new instance of the <see cref="ElementProperty"/> class.</summary>
    /// <param name="obj">The object that owns the property.</param>
    /// <param name="descriptor">The descriptor of the property.</param>
    internal ElementProperty(ElementMarkupObject obj, PropertyDescriptor descriptor)
        : base(obj) => _descriptor = descriptor;

    /// <inheritdoc/>
    public override string Name => _descriptor.Name;

    /// <inheritdoc/>
    public override Type PropertyType => _descriptor.PropertyType;

    /// <inheritdoc/>
    public override PropertyDescriptor PropertyDescriptor => _descriptor;

    /// <inheritdoc/>
    public override bool IsAttached
    {
        get
        {
            UpdateDependencyProperty();
            return _isAttached;
        }
    }

    /// <inheritdoc/>
    public override DependencyProperty DependencyProperty
    {
        get
        {
            UpdateDependencyProperty();
            return _dependencyProperty;
        }
    }

    /// <inheritdoc/>
    public override object Value => ReadValue();

    /// <inheritdoc/>
    public override AttributeCollection Attributes => _descriptor.Attributes;

    /// <summary>Converts null, types, enumerations, arrays and values with a markup extension converter into markup extensions.</summary>
    /// <param name="propertyType">The declared type of the property.</param>
    /// <param name="value">The value.</param>
    /// <param name="context">The serializer context.</param>
    /// <param name="convertEnums">Whether enumeration values are converted to static extensions.</param>
    /// <returns>The markup extension, or the value when it cannot be converted.</returns>
    internal static object CheckForMarkupExtension(Type propertyType, object value, IValueSerializerContext context, bool convertEnums)
    {
        if (value is null)
        {
            return new NullExtension();
        }

        if (value is Expression expression)
        {
            EnsureExpressionRegistration(expression);
        }

        var converter = RPF.RuntimeTypeRegistry.GetConverterForInstance(value);
        if (converter.CanConvertTo(context, typeof(MarkupExtension)))
        {
            return converter.ConvertTo(context, CultureInfo.InvariantCulture, value, typeof(MarkupExtension));
        }

        if (value is Type type)
        {
            // A property that is declared as a type needs no {x:Type} syntax.
            return propertyType == typeof(Type) ? value : new TypeExtension(type);
        }

        if (convertEnums && value is Enum enumValue)
        {
            var typeName = context.GetValueSerializerFor(typeof(Type)).ConvertToString(enumValue.GetType(), context);
            return new StaticExtension($"{typeName}.{enumValue}");
        }

        return value is Array array ? new ArrayExtension(array) : value;
    }

    /// <summary>Registers the internal dynamic-resource expression's converter.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterResourceExpression()
    {
        RPF.RuntimeTypeRegistration<ResourceReferenceExpression>.RegisterConverter();
        return true;
    }

    /// <summary>Registers the built-in binding expression's converter.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterBindingExpression()
    {
        RPF.RuntimeTypeRegistration<System.Windows.Data.BindingExpression>.RegisterConverter();
        return true;
    }

    /// <summary>Registers the built-in multi-binding expression's converter.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterMultiBindingExpression()
    {
        RPF.RuntimeTypeRegistration<System.Windows.Data.MultiBindingExpression>.RegisterConverter();
        return true;
    }

    /// <summary>Registers the built-in priority-binding expression's converter.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterPriorityBindingExpression()
    {
        RPF.RuntimeTypeRegistration<System.Windows.Data.PriorityBindingExpression>.RegisterConverter();
        return true;
    }

    /// <summary>Registers the built-in template-binding expression's converter.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterTemplateBindingExpression()
    {
        RPF.RuntimeTypeRegistration<TemplateBindingExpression>.RegisterConverter();
        return true;
    }

    /// <summary>Registers built-in expression converters when registered discovery is enabled.</summary>
    /// <param name="expression">The expression being serialized.</param>
    private static void EnsureExpressionRegistration(Expression expression)
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return;
        }

        if (expression is RPF.CompiledBindings.ICompiledBindingWriterRegistration compiled)
        {
            compiled.EnsureWriterConverter();
            return;
        }

        var registration = expression switch
        {
            ResourceReferenceExpression => ResourceExpressionRegistration,
            System.Windows.Data.BindingExpression => BindingExpressionRegistration,
            System.Windows.Data.MultiBindingExpression => MultiBindingExpressionRegistration,
            System.Windows.Data.PriorityBindingExpression => PriorityBindingExpressionRegistration,
            TemplateBindingExpression when expression.GetType() == typeof(TemplateBindingExpression) => TemplateBindingExpressionRegistration,
            _ => null,
        };
        _ = registration?.Value;
    }

    /// <summary>Reads the value of the property, converting it to a markup extension unless a serializer can write it as text.</summary>
    /// <returns>The value to write.</returns>
    private object ReadValue()
    {
        var value = ReadRawValue();
        return value is not MarkupExtension && !CanConvertToString(value) ? CheckForMarkupExtension(PropertyType, value, Context, true) : value;
    }

    /// <summary>Reads the value of the property from the dependency property, the template or the descriptor.</summary>
    /// <returns>The value.</returns>
    private object ReadRawValue()
    {
        // Dependency properties are read locally, so that unset values stay unset.
        if (DependencyProperty is { } dp)
        {
            return ReadDependencyPropertyValue(dp);
        }

        // The template content is instantiated in its unoptimized form, so that it reads like markup outside a
        // template. Template bindings show up as TemplateBindingExtension.
        return (Name == TemplateName || Name == VisualTreeName) && Context.Instance is FrameworkTemplate { HasContent: true } template
            ? template.LoadContent()
            : _descriptor.GetValue(Owner.Instance);
    }

    /// <summary>Reads the local value of a dependency property, resolving expressions.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <returns>The value to write.</returns>
    private object ReadDependencyPropertyValue(DependencyProperty dp)
    {
        var dependencyObject = (DependencyObject)Owner.Instance;
        var value = dependencyObject.ReadLocalValue(dp);
        if (value is Expression expression)
        {
            // Expressions are converted to a markup extension when that is requested and possible, and evaluated otherwise.
            EnsureExpressionRegistration(expression);
            var converter = RPF.RuntimeTypeRegistry.GetConverterForInstance(value);
            value = Manager.XamlWriterMode == XamlWriterMode.Expression && converter.CanConvertTo(typeof(MarkupExtension))
                ? converter.ConvertTo(expression, typeof(MarkupExtension))
                : dependencyObject.GetValue(dp);
        }

        // An expression that has no value falls back to the default.
        return value == DependencyProperty.UnsetValue ? dp.GetMetadata(dependencyObject.DependencyObjectType).DefaultValue : value;
    }

    /// <summary>Looks up the dependency property of the descriptor once.</summary>
    private void UpdateDependencyProperty()
    {
        if (_isDependencyPropertyCached)
        {
            return;
        }

        if (DependencyPropertyDescriptor.FromProperty(_descriptor) is { } dpDescriptor)
        {
            _dependencyProperty = dpDescriptor.DependencyProperty;
            _isAttached = dpDescriptor.IsAttached;
        }

        _isDependencyPropertyCached = true;
    }
}
