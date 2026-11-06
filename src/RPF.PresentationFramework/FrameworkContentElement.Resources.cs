// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows;

/// <summary>Provides local resources and lookup through actual framework ownership.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Stores the current local resource scope only after assignment or first access.</summary>
    private ResourceDictionary _resources;

    /// <summary>Gets or sets the local resource scope.</summary>
    [Markup.Ambient]
    public ResourceDictionary Resources
    {
        get
        {
            VerifyAccess();
            _resources ??= new ResourceDictionary();
            _resources.AddOwner(this);
            return _resources;
        }

        set
        {
            VerifyAccess();
            if (ReferenceEquals(_resources, value))
            {
                return;
            }

            var previous = _resources;
            _resources = value;
            previous?.RemoveOwner(this);
            _resources?.AddOwner(this);
            ResourceDictionary.NotifyScopeChanged();
        }
    }

    /// <summary>Reports whether this scope contains local entries to serialize.</summary>
    /// <returns>Whether local entries exist.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeResources() => Resources.Count != 0;

    /// <summary>Finds a required resource through local, ancestor, and application scopes.</summary>
    /// <param name="resourceKey">The required key.</param>
    /// <returns>The stored value, including a stored null.</returns>
    public object FindResource(object resourceKey)
    {
        var value = FrameworkElement.TryFindResource(this, resourceKey, out _, out var found);
        return found ? value : throw new ResourceReferenceKeyNotFoundException($"Resource '{resourceKey}' was not found.", resourceKey);
    }

    /// <summary>Finds an optional resource through local, ancestor, and application scopes.</summary>
    /// <param name="resourceKey">The requested key.</param>
    /// <returns>The stored value, or null when absent.</returns>
    public object TryFindResource(object resourceKey) => FrameworkElement.TryFindResource(this, resourceKey, out _, out _);

    /// <summary>Assigns a live resource expression to a dependency property.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="name">The resource key.</param>
    public void SetResourceReference(DependencyProperty dp, object name)
    {
        ArgumentNullException.ThrowIfNull(dp);
        ArgumentNullException.ThrowIfNull(name);
        VerifyAccess();
        SetValue(dp, new ResourceReferenceExpression(name));
    }
}
