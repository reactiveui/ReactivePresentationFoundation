// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Document root used to resolve XAML event setter handlers.</summary>
public sealed class ConverterParserRoot : ConverterParserBase
{
    /// <summary>Gets or sets the parsed style.</summary>
    public Style? Style { get; set; }

    /// <summary>Gets the number of root handler calls.</summary>
    public int RootCalls { get; private set; }

    /// <summary>A static method which cannot be bound to the instance root.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    public static void StaticHandler(object sender, RoutedEventArgs args) => args.Handled = true;

    /// <summary>Handles a routed event.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    public void Handler(object sender, RoutedEventArgs args) => Private(sender, args);

    /// <summary>A method with an incompatible signature.</summary>
    public void WrongSignature() => RootCalls++;

    /// <summary>Handles a routed event privately.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event arguments.</param>
    private void Private(object sender, RoutedEventArgs args) => RootCalls++;
}
