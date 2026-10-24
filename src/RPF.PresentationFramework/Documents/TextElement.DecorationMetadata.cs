// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Creates canonical mutable per-owner inline decoration defaults.</summary>
public partial class TextElement
{
    /// <summary>Preserves Inline's frozen prototype, per-owner promotion and render-only metadata.</summary>
    /// <returns>The metadata for the Inline-owned decoration property.</returns>
    private static FrameworkPropertyMetadata CreateInlineDecorationsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextDecorationCollection.Empty));
        return metadata;
    }
}
