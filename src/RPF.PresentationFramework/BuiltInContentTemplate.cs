// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>
/// A template that <see cref="ContentPresenter"/> chooses for content without a data template, as WPF's string, access text, element and
/// default templates. The presenter builds the visual itself, so the template has no tree of its own.
/// </summary>
internal sealed class BuiltInContentTemplate : DataTemplate
{
    /// <summary>Initializes a new instance of the <see cref="BuiltInContentTemplate"/> class and seals it.</summary>
    /// <param name="kind">The kind of content the template presents.</param>
    internal BuiltInContentTemplate(BuiltInContentKind kind)
    {
        Kind = kind;
        Seal();
    }

    /// <summary>Gets the kind of content the template presents.</summary>
    internal BuiltInContentKind Kind { get; }
}
