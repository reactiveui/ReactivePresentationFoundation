// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Invalidates enclosing alignment scopes when an equal value changes its assignment source.</summary>
public abstract partial class Inline
{
    /// <summary>Tracks whether the last accepted alignment publication established an explicit scope.</summary>
    private bool _hasPublishedBaselineAlignmentSource;

    /// <inheritdoc/>
    /// <param name="args">The prepared property publication.</param>
    /// <returns>A marker for baseline assignments, or the inherited publication scope.</returns>
    internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args) =>
        ReferenceEquals(args.Property, BaselineAlignmentProperty)
            ? BaselineAlignmentProperty
            : base.PreparePropertyPublication(args);

    /// <inheritdoc/>
    /// <param name="args">The published property values.</param>
    /// <param name="token">The prepared publication marker.</param>
    /// <param name="committed">Whether effective storage accepted this publication.</param>
    internal override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
    {
        if (!ReferenceEquals(token, BaselineAlignmentProperty))
        {
            base.ReleasePropertyPublication(args, token, committed);
            return;
        }

        if (!committed)
        {
            return;
        }

        var hasSource = HasNonDefaultValueSource(BaselineAlignmentProperty);
        var sourceChanged = hasSource != _hasPublishedBaselineAlignmentSource;
        _hasPublishedBaselineAlignmentSource = hasSource;
        if (!sourceChanged || !Equals(args.OldValue, args.NewValue))
        {
            return;
        }

        NotifyChanged(textChanged: false);
    }
}
