// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

// WPF's public namescope contract is nullable-oblivious, including its inputs.
#nullable disable annotations
/// <summary>Registers and resolves unique object names within a XAML namescope.</summary>
public interface INameScope
{
    /// <summary>Finds the object registered under the supplied name.</summary>
    /// <param name="name">The name to find.</param>
    /// <returns>The registered object, or null when no matching object exists.</returns>
    object FindName(string name);

    /// <summary>Registers a name and its object.</summary>
    /// <param name="name">The valid XAML identifier.</param>
    /// <param name="scopedElement">The object to register.</param>
    void RegisterName(string name, object scopedElement);

    /// <summary>Removes an existing registration.</summary>
    /// <param name="name">The registered name.</param>
    void UnregisterName(string name);
}
#nullable restore annotations
