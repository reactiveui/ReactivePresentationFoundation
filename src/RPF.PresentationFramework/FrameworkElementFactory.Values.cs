// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xaml;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows;

/// <summary>Applies actual property expressions and routed handlers to fresh instances.</summary>
public partial class FrameworkElementFactory
{
    /// <summary>Determines whether an instance is part of the tree of a control template: an element that has the templated control, or a content element such as a grid definition.</summary>
    /// <param name="instance">The new target.</param>
    /// <param name="parent">The receiving parent, or null for the root.</param>
    /// <returns>Whether the instance belongs to the tree of a control template.</returns>
    private static bool IsTemplatePart(DependencyObject instance, DependencyObject parent) =>
        instance is FrameworkElement { RawTemplatedParent: not null } ||
        (instance is FrameworkContentElement && parent is FrameworkElement { RawTemplatedParent: not null });

    /// <summary>Produces a markup value or a per-instance copy of an unfrozen freezable.</summary>
    /// <param name="instance">The new target.</param>
    /// <param name="parent">The receiving parent, or null for the root.</param>
    /// <param name="property">The assigned dependency property.</param>
    /// <param name="value">The retained definition value.</param>
    private static void ApplyOrdinaryValue(DependencyObject instance, DependencyObject parent, DependencyProperty property, object value)
    {
        var literal = value is not (MarkupExtension or Expression);
        if (value is MarkupExtension extension)
        {
            value = extension.ProvideValue(new FactoryValueServiceProvider(instance, property));
        }
        else if (value is Freezable { IsFrozen: false } freezable)
        {
            value = freezable.Clone();
        }

        // As in WPF a literal value of a template part has the precedence of the template, so that the triggers of the template replace it.
        if ((literal || property == FrameworkElement.DataContextProperty) && IsTemplatePart(instance, parent))
        {
            instance.SetTemplateValue(property, value);
        }
        else
        {
            instance.SetValue(property, value);
        }
    }

    /// <summary>Checks canonical value, logical-tree, and read-only admission in source order.</summary>
    /// <param name="dp">The proposed property.</param>
    /// <param name="value">The proposed value.</param>
    private void ValidatePropertyValue(DependencyProperty dp, object value)
    {
        if (!dp.IsValidValue(value) && value is not MarkupExtension)
        {
            throw new ArgumentException($"'{value}' is not a valid value for property '{dp.Name}'.");
        }

        if (value is Visual or ContentElement && dp != FrameworkElement.ToolTipProperty)
        {
            throw new NotSupportedException($"'{value}' is not a valid value for 'FrameworkElementFactory.SetValue'; values derived from Visual or ContentElement are not supported.");
        }

        if (!dp.ReadOnly)
        {
            return;
        }

        throw new ArgumentException($"'{GetType().Name}' object cannot specify value for read-only property '{dp.Name}'.");
    }

    /// <summary>Creates independently owned local expressions for each retained property assignment.</summary>
    /// <param name="instance">The new target.</param>
    /// <param name="parent">The receiving parent, or null for the root.</param>
    private void ApplyValues(DependencyObject instance, DependencyObject parent)
    {
        foreach (var pair in _values)
        {
            var value = pair.Value;
            if (value.IsResource)
            {
                ApplyOrdinaryValue(instance, parent, pair.Key, new ResourceReferenceExpression(value.Value));
            }
            else if (value.Value is BindingBase binding)
            {
                if (pair.Key == FrameworkElement.DataContextProperty && instance is FrameworkElement { RawTemplatedParent: not null } element)
                {
                    _ = element.SetTemplateBinding(pair.Key, binding);
                }
                else
                {
                    _ = BindingOperations.SetBinding(instance, pair.Key, binding);
                }
            }
            else
            {
                ApplyOrdinaryValue(instance, parent, pair.Key, value.Value);
            }
        }
    }

    /// <summary>Attaches all handler occurrences using the target's actual routed-event store.</summary>
    /// <param name="instance">The newly constructed target.</param>
    private void ApplyHandlers(DependencyObject instance)
    {
        foreach (var handler in _handlers)
        {
            if (instance is UIElement element)
            {
                element.AddHandler(handler.Event, handler.Handler, handler.HandledEventsToo);
            }
            else if (instance is ContentElement content)
            {
                content.AddHandler(handler.Event, handler.Handler, handler.HandledEventsToo);
            }
            else
            {
                throw new NotSupportedException("The factory target does not support routed-event handlers.");
            }
        }
    }

    /// <summary>Provides actual target and schema services to deferred markup extensions.</summary>
    /// <param name="target">The fresh dependency object.</param>
    /// <param name="property">The dependency property being assigned.</param>
    private sealed class FactoryValueServiceProvider(DependencyObject target, DependencyProperty property) : IServiceProvider, IProvideValueTarget, IXamlSchemaContextProvider
    {
        /// <summary>Gets the actual receiving instance.</summary>
        public object TargetObject => target;

        /// <summary>Gets the actual receiving dependency property.</summary>
        public object TargetProperty => property;

        /// <summary>Gets the same schema used by the public WPF XAML reader.</summary>
        public XamlSchemaContext SchemaContext => XamlReader.GetWpfSchemaContext();

        /// <summary>Returns supported services and leaves unavailable ambient services absent.</summary>
        /// <param name="serviceType">The requested service type.</param>
        /// <returns>This service provider for target or schema requests, otherwise null.</returns>
        public object GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ||
            serviceType == typeof(IXamlSchemaContextProvider) ? this : null;
    }
}
