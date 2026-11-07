// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.XamlSchemaMemberIntegration.Tests;

/// <summary>A positional markup extension.</summary>
public sealed class PositionalExtension : MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="PositionalExtension"/> class.</summary>
    /// <param name="value">The positional argument.</param>
    public PositionalExtension(string value) => Value = value;

    /// <summary>Gets or sets the positional argument.</summary>
    [ConstructorArgument("value")]
    public string Value { get; set; }

    /// <summary>Returns the positional argument.</summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The positional argument.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider) => Value;
}
