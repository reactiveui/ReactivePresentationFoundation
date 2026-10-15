// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides named, parented nonvisual framework content.</summary>
public class FrameworkContentElement : ContentElement
{
    /// <summary>Identifies the explicit content style.</summary>
    public static readonly DependencyProperty StyleProperty = FrameworkElement.StyleProperty.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Stores properties supplied by the current explicit style.</summary>
    private HashSet<DependencyProperty>? _styledProperties;

    /// <summary>Defers ownership callbacks until collection relationships are committed.</summary>
    private int _parentNotificationDepth;

    /// <summary>Gets or sets the explicit content style.</summary>
    public Style? Style { get => GetValue(StyleProperty) as Style; set => SetValue(StyleProperty, value); }

    /// <summary>Gets or sets the content name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets the owning content element.</summary>
    public DependencyObject? Parent
    {
        get;
        internal set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            if (_parentNotificationDepth != 0)
            {
                return;
            }

            OnParentChanged();
        }
    }

    /// <inheritdoc/>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The requested local value.</param>
    public override void SetValue(DependencyProperty dependencyProperty, object? value)
    {
        if (!ReferenceEquals(dependencyProperty, StyleProperty))
        {
            base.SetValue(dependencyProperty, value);
            return;
        }

        var values = new Dictionary<DependencyProperty, object?>();
        if (value is Style style)
        {
            style.CollectValues(GetType(), [with(comparer: ReferenceEqualityComparer.Instance)], values);
        }

        base.SetValue(dependencyProperty, value);
        ApplyStyleValues(values);
    }

    /// <inheritdoc/>
    /// <param name="dependencyProperty">The property identity.</param>
    public override void ClearValue(DependencyProperty dependencyProperty)
    {
        base.ClearValue(dependencyProperty);
        if (!ReferenceEquals(dependencyProperty, StyleProperty))
        {
            return;
        }

        ApplyStyleValues([]);
    }

    /// <summary>Commits logical ownership before publishing collection callbacks.</summary>
    /// <param name="parent">The new logical owner.</param>
    internal void SetParentWithoutNotification(DependencyObject? parent)
    {
        _parentNotificationDepth++;
        try
        {
            Parent = parent;
        }
        finally
        {
            _parentNotificationDepth--;
        }
    }

    /// <summary>Publishes an ownership change after every collection relationship is committed.</summary>
    internal void PublishParentChange() => OnParentChanged();

    /// <summary>Refreshes context-dependent values after logical ownership changes.</summary>
    protected virtual void OnParentChanged()
    {
    }

    /// <summary>Replaces explicit style setter values while preserving higher precedence layers.</summary>
    /// <param name="values">The validated effective style setters.</param>
    private void ApplyStyleValues(Dictionary<DependencyProperty, object?> values)
    {
        _styledProperties ??= [];
        foreach (var property in _styledProperties)
        {
            if (!values.ContainsKey(property))
            {
                ClearStyleValue(property);
            }
        }

        _styledProperties.Clear();
        foreach (var pair in values)
        {
            SetStyleValue(pair.Key, pair.Value);
            _ = _styledProperties.Add(pair.Key);
        }
    }
}
