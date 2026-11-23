// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a <see cref="TextBlock"/> for the UI Automation text pattern; a text block has no selection.</summary>
/// <param name="block">The text block.</param>
internal sealed class TextBlockTextSurface(TextBlock block) : ContainerTextSurface
{
    /// <summary>The text block.</summary>
    private readonly TextBlock _block = block;

    /// <inheritdoc/>
    public override UIElement? RenderScope => _block;

    /// <inheritdoc/>
    public override DependencyObject Owner => _block;

    /// <inheritdoc/>
    public override bool IsReadOnly => true;

    /// <inheritdoc/>
    protected override TextContainer Container => _block.GetTextContainer();

    /// <inheritdoc/>
    protected override TextRange? Selection => null;

    /// <inheritdoc/>
    public override IDisposable? ObserveTextChanges(Action changed)
    {
        EventHandler handler = (_, _) => changed();
        _block.TextContentChanged += handler;
        return new TextChangeSubscription(() => _block.TextContentChanged -= handler);
    }

    /// <inheritdoc/>
    public override int GetOffsetFromPoint(Point point) => _block.GetPositionFromPoint(point, true)?.Utf16Offset ?? -1;
}
