// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
namespace MS.Internal.Text;

/// <summary>Makes the attached <see cref="NumberSubstitution"/> properties inherited and measure-affecting on the framework elements.</summary>
internal static class NumberSubstitutionMetadata
{
    /// <summary>The options of every number substitution property of an element: inherited, and a change lays out and draws the text again.</summary>
    private const FrameworkPropertyMetadataOptions Options =
        FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender;

    /// <summary>Registers the metadata of the number substitution properties for a type of element.</summary>
    /// <param name="owner">The type of element, <see cref="FrameworkElement"/> or <see cref="FrameworkContentElement"/>.</param>
    /// <param name="cultureSource">The default culture source: the user for elements, the text for content elements.</param>
    internal static void Register(Type owner, NumberCultureSource cultureSource)
    {
        NumberSubstitution.CultureSourceProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(cultureSource, Options));
        NumberSubstitution.CultureOverrideProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(null, Options));
        NumberSubstitution.SubstitutionProperty.OverrideMetadata(owner, new FrameworkPropertyMetadata(NumberSubstitutionMethod.AsCulture, Options));
    }
}
