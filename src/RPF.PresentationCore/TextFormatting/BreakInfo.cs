// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>What the line breaker knows about the cluster on one side of a possible break.</summary>
/// <param name="Class">The line breaking class; an embedded object counts as an ideograph.</param>
/// <param name="Before">The condition for a break before an embedded object, or null for other content.</param>
/// <param name="After">The condition for a break after an embedded object, or null for other content.</param>
internal readonly record struct BreakInfo(LineBreakClass Class, LineBreakCondition? Before, LineBreakCondition? After)
{
    /// <summary>Decides whether a line may break, must break or may not break between two clusters.</summary>
    /// <param name="previous">The cluster before the position.</param>
    /// <param name="current">The cluster after the position.</param>
    /// <returns>The decision.</returns>
    internal static BreakDecision Decide(in BreakInfo previous, in BreakInfo current)
    {
        if (previous.After == LineBreakCondition.BreakAlways || current.Before == LineBreakCondition.BreakAlways)
        {
            return BreakDecision.Forced;
        }

        if (previous.After == LineBreakCondition.BreakRestrained || current.Before == LineBreakCondition.BreakRestrained)
        {
            return BreakDecision.No;
        }

        return LineBreakClasses.CanBreak(previous.Class, current.Class) ? BreakDecision.Yes : BreakDecision.No;
    }
}
