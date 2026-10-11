// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests.AttributeTextFixtures;

/// <summary>Returns the parsed argument text for attribute markup extension tests.</summary>
public sealed class AttributeTextExtension : MarkupExtension
{
    /// <summary>Gets or sets the argument value.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Returns the supplied argument text.</summary>
    /// <param name="serviceProvider">The XAML service provider.</param>
    /// <returns>The argument text.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider) => Value;
}
