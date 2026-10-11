// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <summary>Resolves automatic baselines and publishes embedded-child baseline changes.</summary>
public partial class TextBlock
{
    /// <summary>Compares computed baselines using the canonical WPF relative tolerance.</summary>
    /// <param name="first">The earlier computed baseline.</param>
    /// <param name="second">The new computed baseline.</param>
    /// <returns>Whether the finite computed values are within the WPF tolerance.</returns>
    private static bool AreBaselineOffsetsClose(double first, double second)
    {
        const double ToleranceOffset = 10.0;
        const double DoubleEpsilon = 2.220_446_049_250_313_1e-016;
        var epsilon = (Math.Abs(first) + Math.Abs(second) + ToleranceOffset) * DoubleEpsilon;
        var difference = first - second;
        return -epsilon < difference && epsilon > difference;
    }

    /// <summary>Resolves only TextBlock automatic baselines, preserving explicit values unchanged.</summary>
    /// <param name="owner">The text block whose baseline is resolved.</param>
    /// <param name="value">The requested baseline.</param>
    /// <returns>The requested or last measured baseline.</returns>
    private static object CoerceBaselineOffset(DependencyObject owner, object value) =>
        double.IsNaN((double)value) ? ((TextBlock)owner)._measuredBaselineOffset : value;

    /// <summary>Invalidates the actual inline owner after an embedded element's baseline changes.</summary>
    /// <param name="owner">The embedded element whose baseline changed.</param>
    /// <param name="args">The effective property change.</param>
    private static void OnBaselineOffsetChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var container = (owner as FrameworkElement)?.Parent as InlineUIContainer;
        container ??= (owner as Visual)?.ParentVisual is UIElementIsland island ? island.Owner : null;
        if (container is null || !ReferenceEquals(container.Child, owner))
        {
            return;
        }

        if (container.TextBlockOwner is { } block && block._inlineMeasurementDepth != 0)
        {
            block._inlineLayoutRevision++;
            return;
        }

        container.NotifyChanged(false);
    }
}
