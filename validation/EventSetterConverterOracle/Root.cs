// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace EventSetterConverterOracle;

/// <summary>XAML root.</summary>
public sealed class Root : HandlerBase
{
    /// <summary>Gets or sets the style.</summary>
    public Style? Style { get; set; }

    /// <summary>Gets or sets the direct conversion result or exception.</summary>
    public object? Probe { get; set; }

    /// <summary>Gets or sets the writer context type.</summary>
    public string? ProviderType { get; set; }

    /// <summary>Gets or sets the markup extension target type.</summary>
    public string? TargetType { get; set; }

    /// <summary>Gets or sets the invocation count.</summary>
    public int Count { get; set; }

    /// <summary>Static handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    public static void StaticHandler(object sender, RoutedEventArgs args) => args.Handled = true;

    /// <summary>Instance handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    public void Handler(object sender, RoutedEventArgs args) => Private(sender, args);

    /// <summary>Incompatible handler.</summary>
    /// <param name="value">A value.</param>
    public void Wrong(int value) => Count = value;

    /// <summary>Private handler.</summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="args">Event arguments.</param>
    private void Private(object sender, RoutedEventArgs args) => Count++;
}
