// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Constructs independent object graphs through actual content and dependency-property APIs.</summary>
public partial class FrameworkElementFactory
{
    /// <summary>Creates a fresh tree with an independent template scope.</summary>
    /// <param name="nameScope">The template scope, or null to allocate one for this tree.</param>
    /// <param name="initialize">Optional owner-controlled initialization before names, values, and children are applied.</param>
    /// <returns>The new root, or null for a text-only factory.</returns>
    internal DependencyObject CreateInstance(INameScope nameScope = null, Action<DependencyObject> initialize = null)
    {
        if (!_sealed)
        {
            throw new InvalidOperationException("FrameworkElementFactory must be in a sealed template for this operation.");
        }

        return CreateNode(nameScope ?? new NameScope(), initialize, true, null);
    }

    /// <summary>Adds content through the parent's factory child contract.</summary>
    /// <param name="parent">The actual receiver.</param>
    /// <param name="value">The actual child object or text.</param>
    /// <param name="isText">Whether the factory represents a text node.</param>
    private static void AddContent(DependencyObject parent, object value, bool isText)
    {
        if (!isText && TryAddPart(parent, value))
        {
            return;
        }

        if (parent is not IAddChild receiver)
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, ContentMessage, parent.GetType().Name));
        }

        if (isText)
        {
            receiver.AddText((string)value);
        }
        else
        {
            receiver.AddChild(value);
        }
    }

    /// <summary>Gives a child to a parent that takes it as one of its parts, as a grid takes its definitions and a track its repeat buttons and thumb.</summary>
    /// <param name="parent">The actual receiver.</param>
    /// <param name="value">The child object.</param>
    /// <returns>Whether the parent took the child as a part.</returns>
    private static bool TryAddPart(DependencyObject parent, object value) => parent switch
    {
        Grid grid => TryAddGridDefinition(grid, value),
        Controls.Primitives.Track track => TryAddTrackPart(track, value),
        Controls.Primitives.BulletDecorator decorator => TryAddBullet(decorator, value),
        _ => false,
    };

    /// <summary>
    /// Sets the parts of a track from its children, which stand in for the property elements of a XAML template: the first repeat button
    /// is the decrease button, the second the increase button, and a thumb is the thumb.
    /// </summary>
    /// <param name="track">The parent track.</param>
    /// <param name="value">The child object.</param>
    /// <returns>Whether the child was a part of the track.</returns>
    private static bool TryAddTrackPart(Controls.Primitives.Track track, object value)
    {
        if (value is Controls.Primitives.Thumb thumb)
        {
            track.Thumb = thumb;
            return true;
        }

        if (value is not Controls.Primitives.RepeatButton button)
        {
            return false;
        }

        if (track.DecreaseRepeatButton is null)
        {
            track.DecreaseRepeatButton = button;
        }
        else
        {
            track.IncreaseRepeatButton = button;
        }

        return true;
    }

    /// <summary>
    /// Sets the bullet of a bullet decorator from its first child, which stands in for the Bullet property element of a XAML template; the second
    /// child is the child of the decorator.
    /// </summary>
    /// <param name="decorator">The parent decorator.</param>
    /// <param name="value">The child object.</param>
    /// <returns>Whether the child became the bullet.</returns>
    private static bool TryAddBullet(Controls.Primitives.BulletDecorator decorator, object value)
    {
        if (value is not UIElement bullet || decorator.Bullet is not null || decorator.Child is not null)
        {
            return false;
        }

        decorator.Bullet = bullet;
        return true;
    }

    /// <summary>Attaches legacy direct grid definition children to their collections.</summary>
    /// <param name="grid">The parent grid.</param>
    /// <param name="value">The child object.</param>
    /// <returns>Whether the child was a grid definition.</returns>
    private static bool TryAddGridDefinition(Grid grid, object value)
    {
        if (value is ColumnDefinition column)
        {
            grid.ColumnDefinitions.Add(column);
            return true;
        }

        if (value is not RowDefinition row)
        {
            return false;
        }

        grid.RowDefinitions.Add(row);
        return true;
    }

    /// <summary>Constructs one element with property values, event handlers, names, and actual children.</summary>
    /// <param name="scope">The scope shared by this one instantiated tree.</param>
    /// <param name="initialize">The caller's checked owner initialization hook.</param>
    /// <param name="isRoot">Whether to attach the tree's scope to this node.</param>
    /// <param name="parent">The receiving parent, or null for the independent root.</param>
    /// <returns>A fresh element, or null for a text node.</returns>
    private DependencyObject CreateNode(INameScope scope, Action<DependencyObject> initialize, bool isRoot, DependencyObject parent)
    {
        if (_text is not null)
        {
            return null;
        }

        var instance = (DependencyObject)RPF.FrameworkElementFactoryTypeRegistry.Create(_type);
        var initialization = instance as ISupportInitialize;
        initialization?.BeginInit();
        initialize?.Invoke(instance);
        if (parent is not null)
        {
            AddContent(parent, instance, false);
        }

        if (isRoot)
        {
            NameScope.SetNameScope(instance, scope);
        }

        ApplyName(instance, scope);
        ApplyValues(instance, parent);
        ApplyHandlers(instance);
        PopulateChildren(instance, scope, initialize);
        initialization?.EndInit();
        return instance;
    }

    /// <summary>Registers explicit names in the tree's own scope and assigns the element name property.</summary>
    /// <param name="instance">The newly constructed object.</param>
    /// <param name="scope">The scope shared by this instantiated template.</param>
    private void ApplyName(DependencyObject instance, INameScope scope)
    {
        if (_name?.StartsWith(GeneratedNamePrefix, StringComparison.Ordinal) != false)
        {
            return;
        }

        if (instance is FrameworkElement element)
        {
            element.Name = _name;
        }
        else if (instance is FrameworkContentElement content)
        {
            content.Name = _name;
        }

        scope.RegisterName(_name, instance);
    }

    /// <summary>Feeds children and text through the receiving type's existing content contract.</summary>
    /// <param name="instance">The newly constructed content receiver.</param>
    /// <param name="scope">The tree's shared scope.</param>
    /// <param name="initialize">The checked initialization hook for fresh descendants.</param>
    private void PopulateChildren(DependencyObject instance, INameScope scope, Action<DependencyObject> initialize)
    {
        for (var child = _firstChild; child is not null; child = child._nextSibling)
        {
            if (child._text is not null)
            {
                AddContent(instance, child._text, true);
            }
            else
            {
                _ = child.CreateNode(scope, initialize, false, instance);
            }
        }
    }
}
