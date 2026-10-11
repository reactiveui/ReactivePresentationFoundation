// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes paragraph-level text decorations.</summary>
public partial class Paragraph
{
    /// <summary>Identifies the shared paragraph text decorations.</summary>
    public static new readonly DependencyProperty TextDecorationsProperty = Inline.TextDecorationsProperty.AddOwner(typeof(Paragraph), CreateParagraphDecorationsMetadata());

    /// <summary>Gets or sets decorations applied to the paragraph's text.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextDecorations collection.")]
    public new TextDecorationCollection TextDecorations { get => (TextDecorationCollection)GetValue(TextDecorationsProperty); set => SetValue(TextDecorationsProperty, value); }
#nullable restore annotations

    /// <summary>Creates render metadata with a mutable per-owner decoration default.</summary>
    /// <returns>The paragraph metadata.</returns>
    private static FrameworkPropertyMetadata CreateParagraphDecorationsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextDecorationCollection.Empty));
        return metadata;
    }
}
