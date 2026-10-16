// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Provides the resource key and error for a BAML localization error notification.</summary>
public class BamlLocalizerErrorNotifyEventArgs : EventArgs
{
    /// <summary>Stores the resource associated with the error.</summary>
    private readonly BamlLocalizableResourceKey _key;

    /// <summary>Stores the localization error.</summary>
    private readonly BamlLocalizerError _error;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizerErrorNotifyEventArgs"/> class.</summary>
    /// <param name="key">The resource associated with the error.</param>
    /// <param name="error">The error encountered during localization.</param>
    internal BamlLocalizerErrorNotifyEventArgs(BamlLocalizableResourceKey key, BamlLocalizerError error)
    {
        _key = key;
        _error = error;
    }

    /// <summary>Gets the localization error.</summary>
    public BamlLocalizerError Error => _error;

    /// <summary>Gets the resource key associated with the error.</summary>
    public BamlLocalizableResourceKey Key => _key;
}

#nullable restore annotations
