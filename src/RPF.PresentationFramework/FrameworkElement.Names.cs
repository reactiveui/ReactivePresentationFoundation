// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides name lookup and scope change notifications.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the element name without automatically changing registered namescope aliases.</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name),
        typeof(string),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.None, static (owner, _) => ((FrameworkElement)owner).NotifyNamesChanged()) { IsAnimationProhibited = true },
        IsValidElementName);

    /// <summary>Notifies named bindings when lookup contents change.</summary>
    internal event EventHandler? NamesChanged;

    /// <summary>Notifies named bindings when an observed ancestor changes parent.</summary>
    internal event EventHandler? NameScopeParentChanged;

    /// <summary>Removes a registered name and refreshes bindings that resolve it.</summary>
    /// <param name="name">The nonempty registered name.</param>
    public void UnregisterName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        VerifyAccess();
        if (!_names.Remove(name))
        {
            throw new ArgumentException("The name is not registered in this scope.", nameof(name));
        }

        NotifyNamesChanged();
    }

    /// <summary>Finds a name without entering another template's scope.</summary>
    /// <param name="name">The source name.</param>
    /// <param name="templateOwner">The template scope owner.</param>
    /// <returns>The named source, or null when unavailable.</returns>
    internal object? FindBindingName(string name, Control? templateOwner)
    {
        if (_names.TryGetValue(name, out var registered))
        {
            return registered;
        }

        if (string.Equals(Name, name, StringComparison.Ordinal))
        {
            return this;
        }

        foreach (var visual in VisualChildren)
        {
            if (visual is FrameworkElement child && ReferenceEquals(child.TemplatedParent, templateOwner)
                && child.FindBindingName(name, templateOwner) is { } source)
            {
                return source;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    protected override void OnVisualChildrenChanged()
    {
        NamesChanged?.Invoke(this, EventArgs.Empty);
        base.OnVisualChildrenChanged();
    }

    /// <summary>Validates the documented letter/underscore then letter/digit/underscore name grammar.</summary>
    /// <param name="value">The proposed property value.</param>
    /// <returns>Whether the name is empty or follows the supported identifier grammar.</returns>
    private static bool IsValidElementName(object? value)
    {
        if (value is not string name)
        {
            return false;
        }

        if (name.Length == 0)
        {
            return true;
        }

        if (name[0] != '_' && !char.IsLetter(name[0]))
        {
            return false;
        }

        foreach (var character in name.AsSpan(1))
        {
            if (character != '_' && !char.IsLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Notifies lookup observers in the affected ancestor scopes.</summary>
    private void NotifyNamesChanged()
    {
        for (Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is FrameworkElement element)
            {
                element.NamesChanged?.Invoke(element, EventArgs.Empty);
            }
        }
    }
}
