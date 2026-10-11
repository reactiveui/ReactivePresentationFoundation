// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the inherited language of framework content.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the inherited language attached property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty LanguageProperty = DependencyProperty.RegisterAttached(
        nameof(Language),
        typeof(Markup.XmlLanguage),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(
            Markup.XmlLanguage.GetLanguage("en-US"),
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));
#nullable restore annotations

    /// <summary>Gets or sets the language used for this element and its descendants.</summary>
#nullable disable annotations
    public Markup.XmlLanguage Language { get => (Markup.XmlLanguage)GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }
#nullable restore annotations
}
