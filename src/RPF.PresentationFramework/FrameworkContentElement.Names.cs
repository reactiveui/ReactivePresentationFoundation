// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Resolves owning name scopes through logical ownership and inheritance mentors.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Identifies the content name without changing explicit namescope registrations.</summary>
#nullable disable annotations
    public static readonly DependencyProperty NameProperty = FrameworkElement.NameProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(string.Empty));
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

    /// <summary>Finds a registered object in the nearest owning name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
    /// <returns>The registered object, or null when no scope or registration is available.</returns>
#nullable disable annotations
    public object FindName(string name)
#nullable restore annotations
        => FrameworkElement.FindScope(this)?.FindName(name)!;

    /// <summary>Registers an object in the nearest owning name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
    /// <param name="scopedElement">The object forwarded to the selected scope.</param>
#nullable disable annotations
    public void RegisterName(string name, object scopedElement)
#nullable restore annotations
    {
        var scope = FrameworkElement.FindScope(this) ?? throw new InvalidOperationException("No name scope is available for this content element.");
        scope.RegisterName(name, scopedElement);
    }

    /// <summary>Removes a registration from the nearest owning name scope.</summary>
    /// <param name="name">The name forwarded to the selected scope.</param>
#nullable disable annotations
    public void UnregisterName(string name)
#nullable restore annotations
    {
        var scope = FrameworkElement.FindScope(this) ?? throw new InvalidOperationException("No name scope is available for this content element.");
        scope.UnregisterName(name);
    }
}
