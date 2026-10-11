// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Describes a resource dictionary that was unloaded.</summary>
public class ResourceDictionaryUnloadedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryUnloadedEventArgs"/> class.</summary>
    /// <param name="resourceDictionaryInfo">The unloaded dictionary description.</param>
    internal ResourceDictionaryUnloadedEventArgs(ResourceDictionaryInfo resourceDictionaryInfo)
    {
        ResourceDictionaryInfo = resourceDictionaryInfo;
    }

    /// <summary>Gets the description of the unloaded resource dictionary.</summary>
    public ResourceDictionaryInfo ResourceDictionaryInfo { get; }
}

#nullable restore annotations
