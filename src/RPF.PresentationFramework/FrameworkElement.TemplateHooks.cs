// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides owner-thread hooks and lookup for actual applied template trees.</summary>
public partial class FrameworkElement
{
    /// <summary>Runs when a supported current control template has completed its attachment and trigger setup.</summary>
    public virtual void OnApplyTemplate() => VerifyAccess();

    /// <summary>Dispatches lookup to the implementation owning an actual control template root.</summary>
    /// <param name="childName">The requested template name.</param>
    /// <returns>Null for an element without a supported control template.</returns>
    internal virtual DependencyObject? GetTemplateChildCore(string childName) => null;

    /// <summary>Finds a named dependency object in this element's instantiated control template.</summary>
    /// <param name="childName">The requested name in the actual template scope.</param>
    /// <returns>The named dependency object, or null when this element has no matching template child.</returns>
#nullable disable annotations
    protected internal DependencyObject GetTemplateChild(string childName)
#nullable restore annotations
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(childName);
        return string.IsNullOrWhiteSpace(childName) ? null : GetTemplateChildCore(childName);
    }
}
