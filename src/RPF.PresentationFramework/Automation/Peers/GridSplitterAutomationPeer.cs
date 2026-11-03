// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="GridSplitter"/> to automation clients.</summary>
public class GridSplitterAutomationPeer : ThumbAutomationPeer, ITransformProvider
{
    /// <summary>The message used when automation requests a transform the grid splitter does not support.</summary>
    private const string TransformNotSupportedMessage = "The grid splitter cannot be transformed through automation.";

    /// <summary>Initializes a new instance of the <see cref="GridSplitterAutomationPeer"/> class.</summary>
    /// <param name="owner">The grid splitter.</param>
    public GridSplitterAutomationPeer(GridSplitter owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanMove => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanResize => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate => false;

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new InvalidOperationException(TransformNotSupportedMessage);

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height) => throw new InvalidOperationException(TransformNotSupportedMessage);

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new InvalidOperationException(TransformNotSupportedMessage);

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Transform ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(GridSplitter);
}
