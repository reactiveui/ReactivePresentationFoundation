// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Resolves explicit name scopes through the existing content and visual ownership graph.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Identifies the content name without changing explicit namescope registrations.</summary>
#nullable disable annotations
    public static readonly DependencyProperty NameProperty = FrameworkElement.NameProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(string.Empty) { IsAnimationProhibited = true });
#nullable restore annotations

    /// <summary>Gets or sets the content name through the shared name dependency property.</summary>
    [MergableProperty(false)]
    [Localizability(LocalizationCategory.NeverLocalize)]
#nullable disable annotations
    public string Name
#nullable restore annotations
    {
        get => (string)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>Finds a registered object in the nearest explicit name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
    /// <returns>The registered object, or null when no scope or registration is available.</returns>
#nullable disable annotations
    public object FindName(string name)
#nullable restore annotations
        => ResolveContentNameScope()?.FindName(name)!;

    /// <summary>Registers an object in the nearest explicit name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
    /// <param name="scopedElement">The object forwarded to the selected scope.</param>
#nullable disable annotations
    public void RegisterName(string name, object scopedElement)
#nullable restore annotations
    {
        var scope = ResolveContentNameScope() ?? throw new InvalidOperationException("No name scope is available for this content element.");
        scope.RegisterName(name, scopedElement);
    }

    /// <summary>Removes a registration from the nearest explicit name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
#nullable disable annotations
    public void UnregisterName(string name)
#nullable restore annotations
    {
        var scope = ResolveContentNameScope() ?? throw new InvalidOperationException("No name scope is available for this content element.");
        scope.UnregisterName(name);
    }

    /// <summary>Reads supported existing parent storage without formatting fallback or value callbacks.</summary>
    /// <param name="current">The object whose parent is required.</param>
    /// <returns>The current supported logical or physical parent.</returns>
    private static DependencyObject? GetContentNameScopeParent(DependencyObject current) => current switch
    {
        FrameworkContentElement content => content.Parent,
        FrameworkElement element => element.Parent ?? VisualTreeHelper.GetParent(element),
        Visual visual => VisualTreeHelper.GetParent(visual),
        _ => null,
    };

    /// <summary>Captures one scope while bounding callback-driven ancestry changes by the initial depth.</summary>
    /// <returns>The first observed explicit scope, or null when the observed route ends.</returns>
    private Markup.INameScope? ResolveContentNameScope()
    {
        VerifyAccess();
        var remaining = CountContentNameScopeAncestors();
        DependencyObject? current = this;
        while (current is not null && remaining != 0)
        {
            var scope = NameScope.GetNameScope(current);
            if (scope is not null)
            {
                return scope;
            }

            current = GetContentNameScopeParent(current);
            remaining--;
        }

        if (current is null)
        {
            return null;
        }

        throw new InvalidOperationException("The name-scope ancestry changed beyond its initial traversal budget.");
    }

    /// <summary>Counts the initial callback-free ownership route, including this receiver.</summary>
    /// <returns>The representable number of objects on the initial route.</returns>
    private int CountContentNameScopeAncestors()
    {
        var count = 0;
        for (DependencyObject? current = this; current is not null; current = GetContentNameScopeParent(current))
        {
            if (count == int.MaxValue)
            {
                throw new InvalidOperationException("The name-scope ancestry exceeds the representable traversal budget.");
            }

            count++;
        }

        return count;
    }
}
