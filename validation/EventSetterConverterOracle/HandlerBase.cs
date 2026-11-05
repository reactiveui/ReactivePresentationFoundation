// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace EventSetterConverterOracle;

/// <summary>Inherited handler container.</summary>
public class HandlerBase
{
    /// <summary>Gets or sets the inherited invocation count.</summary>
    public int InheritedCount { get; set; }

    /// <summary>Inherited handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    public void Inherited(object sender, RoutedEventArgs args) => ProtectedInherited(sender, args);

    /// <summary>Protected handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    protected void ProtectedInherited(object sender, RoutedEventArgs args) => PrivateInherited(sender, args);

    /// <summary>Private inherited handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    private void PrivateInherited(object sender, RoutedEventArgs args) => InheritedCount++;
}
