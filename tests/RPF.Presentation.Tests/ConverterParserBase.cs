// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Base containing inherited XAML handler methods.</summary>
public class ConverterParserBase
{
    /// <summary>Gets the number of invocations.</summary>
    public int Calls { get; private set; }

    /// <summary>Handles a routed event.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    public void Inherited(object sender, RoutedEventArgs args) => PrivateInherited(sender, args);

    /// <summary>Handles a routed event.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    protected void ProtectedInherited(object sender, RoutedEventArgs args) => Calls++;

    /// <summary>Handles a routed event using a private inherited method.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    private void PrivateInherited(object sender, RoutedEventArgs args) => ProtectedInherited(sender, args);
}
