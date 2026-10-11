// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides initialization notification coalescing and unsupported dictionary name services.</summary>
[Localizability(LocalizationCategory.Ignore)]
[Markup.Ambient]
[Markup.UsableDuringInitialization(true)]
public partial class ResourceDictionary : ISupportInitialize, Markup.INameScope
{
    /// <summary>Starts an initialization phase without hiding accepted resource edits.</summary>
    public void BeginInit()
    {
        lock (_gate)
        {
            if (_gate.IsInitializing)
            {
                throw new InvalidOperationException("The resource dictionary is already initializing.");
            }

            _gate.IsInitializing = true;
        }
    }

    /// <summary>Closes the current initialization phase before notifying resource consumers.</summary>
    public void EndInit()
    {
        lock (_gate)
        {
            if (!_gate.IsInitializing)
            {
                throw new InvalidOperationException("The resource dictionary is not initializing.");
            }

            _gate.IsInitializing = false;
        }

        AdvanceVersion();
        PublishMutation(true, this);
    }

    /// <summary>Returns null because resource dictionaries do not support name lookup.</summary>
    /// <param name="name">The unused name.</param>
    /// <returns>Always null.</returns>
#nullable disable annotations
    public object FindName(string name)
#nullable restore annotations
        => null!;

    /// <summary>Rejects name registration because resource dictionaries do not support name scopes.</summary>
    /// <param name="name">The unused name.</param>
    /// <param name="scopedElement">The unused element.</param>
#nullable disable annotations
    public void RegisterName(string name, object scopedElement)
#nullable restore annotations
        => throw new NotSupportedException("Resource dictionaries do not support name registration.");

    /// <summary>Rejects name removal because resource dictionaries do not support name scopes.</summary>
    /// <param name="name">The unused name.</param>
#nullable disable annotations
    public void UnregisterName(string name)
#nullable restore annotations
        => throw new NotSupportedException("Resource dictionaries do not support name registration.");
}
