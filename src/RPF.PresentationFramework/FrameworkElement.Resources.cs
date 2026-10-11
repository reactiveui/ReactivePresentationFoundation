// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Source behavior follows dotnet/wpf FrameworkElement.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
#nullable disable annotations
namespace System.Windows;

/// <summary>Provides the local resource scope for a framework element.</summary>
public partial class FrameworkElement
{
    /// <summary>Stores the local resource scope after assignment or first access.</summary>
    private ResourceDictionary _resources;

    /// <summary>Gets or sets the local resource scope.</summary>
    [Markup.Ambient]
    public ResourceDictionary Resources
    {
        get
        {
            if (_resources is null)
            {
                var resources = new ResourceDictionary();
                resources.AddOwner(this);
                _resources = resources;
                OnResourcesCreated(resources);
            }

            return _resources;
        }

        set
        {
            var previous = _resources;
            _resources = value;
            previous?.RemoveOwner(this);
            OnResourcesAssigned(value);
            value?.AddOwner(this);
            if (ReferenceEquals(previous, value))
            {
                return;
            }

            ResourceDictionary.NotifyScopeChanged();
        }
    }

    /// <summary>Reports whether this scope contains local entries to serialize.</summary>
    /// <returns>Whether local entries exist.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeResources() => Resources.Count != 0;

    /// <summary>Tells the element that its resources were created by the first read. A window follows the merged dictionaries of its resources from here.</summary>
    /// <param name="resources">The created resources.</param>
    internal virtual void OnResourcesCreated(ResourceDictionary resources)
    {
    }

    /// <summary>Tells the element that its resources were assigned. A window adds the Fluent dictionary of its theme mode here.</summary>
    /// <param name="resources">The assigned resources, or null.</param>
    internal virtual void OnResourcesAssigned(ResourceDictionary resources)
    {
    }
}
#nullable restore annotations
