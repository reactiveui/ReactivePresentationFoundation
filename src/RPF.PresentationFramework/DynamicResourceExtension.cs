// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace System.Windows;

/// <summary>Creates an expression that resolves a resource whenever its resource scope changes.</summary>
[TypeConverter(typeof(DynamicResourceExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
#nullable disable annotations
public class DynamicResourceExtension : MarkupExtension
{
    /// <summary>The key retained independently of any target.</summary>
    private object _resourceKey;

    /// <summary>Initializes a new instance of the <see cref="DynamicResourceExtension"/> class.</summary>
    public DynamicResourceExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DynamicResourceExtension"/> class.</summary>
    /// <param name="resourceKey">The key to resolve.</param>
    public DynamicResourceExtension(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        _resourceKey = resourceKey;
    }

    /// <summary>Gets or sets the resource dictionary key.</summary>
    [ConstructorArgument("resourceKey")]
    public object ResourceKey
    {
        get => _resourceKey;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _resourceKey = value;
        }
    }

    /// <summary>Creates an unattached expression without assigning the receiving property.</summary>
    /// <param name="serviceProvider">Optional target services.</param>
    /// <returns>A fresh resource expression.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (ResourceKey is null)
        {
            throw new InvalidOperationException(DynamicResourceResources.GetString("MarkupExtensionResourceKey"));
        }

        if (serviceProvider?.GetService(typeof(IProvideValueTarget)) is IProvideValueTarget target && target.TargetObject is not null
            && target.TargetProperty is not DependencyProperty)
        {
            if (TryHandleMarkupExtension(serviceProvider, target))
            {
                return new ResourceReferenceExpression(ResourceKey);
            }

            ValidateTarget(target);
        }

        return new ResourceReferenceExpression(ResourceKey);
    }

    /// <summary>Offers the extension to the canonical target handler before validating the member type.</summary>
    /// <param name="serviceProvider">The target services.</param>
    /// <param name="target">The receiving object and member.</param>
    /// <returns>Whether the target handler accepted the extension.</returns>
    private bool TryHandleMarkupExtension(IServiceProvider serviceProvider, IProvideValueTarget target)
    {
        if (target.TargetProperty is not PropertyInfo targetProperty
            || serviceProvider.GetService(typeof(System.Xaml.IXamlSchemaContextProvider)) is not System.Xaml.IXamlSchemaContextProvider schemaProvider)
        {
            return false;
        }

        var targetType = schemaProvider.SchemaContext.GetXamlType(target.TargetObject.GetType());
        var member = targetType?.GetMember(targetProperty.Name);
        var handler = targetType?.Invoker.SetMarkupExtensionHandler;
        if (member is null || handler is null)
        {
            return false;
        }

        var arguments = new XamlSetMarkupExtensionEventArgs(member, this, serviceProvider);
        handler(target.TargetObject, arguments);
        return arguments.Handled;
    }

    /// <summary>Validates an unhandled CLR member using the localized target diagnostic.</summary>
    /// <param name="target">The receiving object and member.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "CA1508",
        Justification = "Custom value-target services can return null TargetProperty; retain canonical collection diagnostics.")]
    private void ValidateTarget(IProvideValueTarget target)
    {
        var memberType = target.TargetProperty switch
        {
            PropertyInfo property => property.PropertyType,
            MethodInfo method when method.GetParameters().Length == 2 => method.GetParameters()[1].ParameterType,
            _ => null,
        };
        if (memberType is not null && typeof(MarkupExtension).IsAssignableFrom(memberType) && memberType.IsAssignableFrom(GetType()))
        {
            return;
        }

        var message = target.TargetProperty is MemberInfo member
            ? DynamicResourceResources.Format("MarkupExtensionDynamicOrBindingOnClrProp", GetType().Name, member.Name, target.TargetObject.GetType().Name)
            : DynamicResourceResources.Format("MarkupExtensionDynamicOrBindingInCollection", GetType().Name, (target.TargetProperty ?? target.TargetObject).GetType().Name);
        throw new XamlParseException(message);
    }
}
#nullable restore annotations
