// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides name lookup and scope change notifications.</summary>
public partial class FrameworkElement
{
    /// <summary>Stores the element's name.</summary>
    private string _name = string.Empty;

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
    internal object? FindBindingName(string name, Controls.Control? templateOwner)
    {
        if (_names.TryGetValue(name, out var registered))
        {
            return registered;
        }

        if (string.Equals(_name, name, StringComparison.Ordinal))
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
