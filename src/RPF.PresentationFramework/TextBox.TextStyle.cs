// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBox.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Tracks the text properties that the text of a text box is measured and drawn with.</summary>
public partial class TextBox
{
    /// <summary>Gives the number substitution properties the inheritance and invalidation that WPF gives them on its framework elements.</summary>
    private static void OverrideNumberSubstitutionMetadata()
    {
        const FrameworkPropertyMetadataOptions Options = FrameworkPropertyMetadataOptions.Inherits
            | FrameworkPropertyMetadataOptions.AffectsMeasure
            | FrameworkPropertyMetadataOptions.AffectsRender;
        NumberSubstitution.CultureSourceProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(NumberCultureSource.User, Options));
        NumberSubstitution.SubstitutionProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(NumberSubstitutionMethod.AsCulture, Options));
    }

    /// <summary>Creates the render-only metadata of the text decorations with a per-owner mutable default, as WPF registers them for the text box.</summary>
    /// <returns>The unsealed property metadata.</returns>
    private static FrameworkPropertyMetadata CreateTextDecorationsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextDecorationCollection.Empty));
        return metadata;
    }

    /// <summary>Determines whether a property is one of the text properties that the text is measured and drawn with.</summary>
    /// <param name="property">The property.</param>
    /// <returns>True when a change of the property changes the text style.</returns>
    private static bool IsTextStyleProperty(DependencyProperty property) =>
        property == FontFamilyProperty
        || property == FontSizeProperty
        || property == FontWeightProperty
        || property == FontStyleProperty
        || property == FontStretchProperty
        || property == LanguageProperty
        || property.OwnerType == typeof(Typography)
        || property.OwnerType == typeof(NumberSubstitution);

    /// <summary>Drops the captured text style when a property that is part of it changed.</summary>
    /// <param name="property">The property that changed.</param>
    private void InvalidateTextStyle(DependencyProperty property)
    {
        if (!IsTextStyleProperty(property))
        {
            return;
        }

        _textStyle = null;
    }
}
