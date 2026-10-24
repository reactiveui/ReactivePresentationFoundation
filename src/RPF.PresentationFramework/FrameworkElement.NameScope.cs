// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Resolves owning name scopes using logical ancestry and inheritance mentors.</summary>
public partial class FrameworkElement
{
    /// <summary>Finds the owning scope through logical parents and inheritance mentors.</summary>
    /// <param name="owner">The object whose owning namescope is required.</param>
    /// <returns>The first observed intrinsic or attached namescope, or null.</returns>
    internal static Markup.INameScope? FindScope(DependencyObject owner)
    {
        if (owner is Markup.INameScope intrinsicScope)
        {
            return intrinsicScope;
        }

        owner.VerifyAccess();
        var remaining = CountNameScopeAncestors(owner);
        DependencyObject? current = owner;
        while (current is not null && remaining != 0)
        {
            // WPF's NameScopeFromObject gives an object's own INameScope precedence.
            var scope = current as Markup.INameScope ?? NameScope.GetNameScope(current);
            if (scope is not null)
            {
                return scope;
            }

            current = GetNameScopeParent(current);
            remaining--;
        }

        return current is null
            ? null
            : throw new InvalidOperationException("The name-scope ancestry changed beyond its initial traversal budget.");
    }
}
