// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Seals factory definitions in canonical node and property order.</summary>
public partial class FrameworkElementFactory
{
    /// <summary>Allocates process-wide generated child identifiers.</summary>
    private static int _generatedNameId;

    /// <summary>Validates and seals this node before visiting its live child chain.</summary>
    internal void Seal()
    {
        if (_sealed)
        {
            return;
        }

        if (_type is null && _text is null)
        {
            throw new InvalidOperationException("Must have non-null type.");
        }

        if (_firstChild is not null && !CanHaveChildren(_type))
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, ContentMessage, _type.Name));
        }

        if (_name?.StartsWith(GeneratedNamePrefix, StringComparison.Ordinal) == true)
        {
            throw new InvalidOperationException($"'{_name}' ChildName is not valid. Naming pattern is reserved.");
        }

        _name = _name is null
            ? GeneratedNamePrefix + Interlocked.Increment(ref _generatedNameId).ToString(CultureInfo.InvariantCulture)
            : string.Intern(_name);

        AutoAliasRowPresenter();
        SealValues();

        _sealed = true;
        for (var child = _firstChild; child is not null; child = child._nextSibling)
        {
            child.Seal();
        }
    }

    /// <summary>Tells whether a factory of a type can have children: one that adds children, or a track, whose children are its parts.</summary>
    /// <param name="type">The type of the factory.</param>
    /// <returns>Whether the type can have children.</returns>
    private static bool CanHaveChildren(Type type) => typeof(IAddChild).IsAssignableFrom(type) || typeof(Track).IsAssignableFrom(type);

    /// <summary>Gives a row presenter the content and the column collection of the templated parent, as WPF does for a row presenter in a template, unless the template sets them.</summary>
    private void AutoAliasRowPresenter()
    {
        if (!typeof(GridViewRowPresenter).IsAssignableFrom(_type))
        {
            return;
        }

        if (!IsValueDefined(GridViewRowPresenter.ContentProperty))
        {
            UpdatePropertyValue(GridViewRowPresenter.ContentProperty, new(new TemplateBindingExtension(ContentControl.ContentProperty), false));
        }

        if (IsValueDefined(GridViewRowPresenterBase.ColumnsProperty))
        {
            return;
        }

        UpdatePropertyValue(GridViewRowPresenterBase.ColumnsProperty, new(new TemplateBindingExtension(GridView.ColumnCollectionProperty), false));
    }

    /// <summary>Tells whether the factory has a value for a property.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether a value was set.</returns>
    private bool IsValueDefined(DependencyProperty property)
    {
        lock (_synchronized)
        {
            for (var index = 0; index < _values.Count; index++)
            {
                if (_values[index].Key == property)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Seals each live property occurrence and writes it back in canonical order.</summary>
    private void SealValues()
    {
        lock (_synchronized)
        {
            for (var index = 0; index < _values.Count; index++)
            {
                var propertyValue = _values[index];
                StyleSealContext.SealValue(propertyValue.Value.Value);
                _values[index] = propertyValue;
            }
        }
    }
}
