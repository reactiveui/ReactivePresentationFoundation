// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
#nullable disable annotations
namespace System.Windows.Controls;

/// <content>
/// The distribution of star definitions (ResolveStarMaxDiscrepancy and the star phases of SetFinalSizeMaxDiscrepancy, the algorithms
/// that run unless the Switch.System.Windows.Controls.Grid.StarDefinitionsCanExceedAvailableSpace switch selects the legacy ones).
/// </content>
public partial class Grid
{
    /// <summary>The ratio below which the remaining star weight is recomputed instead of subtracted: losing more than eight bits of precision.</summary>
    private const double StarFactor = 1.0 / 256.0;

    /// <summary>The base of the powers the scale and the comparison of ratios use.</summary>
    private const double LogBase = 2.0;

    /// <summary>The number of extra powers of two the scale of the star weights keeps below the overflow limit.</summary>
    private const double ScaleParanoia = 4.0;

    /// <summary>The comparison that orders definitions by ascending minimum ratio from the end of the list.</summary>
    private static readonly Comparison<DefinitionBase> MinRatioComparer = CompareMinRatio;

    /// <summary>The comparison that orders definitions by maximum ratio.</summary>
    private static readonly Comparison<DefinitionBase> MaxRatioComparer = CompareMaxRatio;

    /// <summary>The comparison that orders definitions by star weight.</summary>
    private static readonly Comparison<DefinitionBase> StarWeightComparer = CompareStarWeight;

    /// <summary>Phase 1: counts the star definitions, marks them unresolved and scales the weights so that their sum cannot overflow.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void PrepareStarWeights(DefinitionBase[] definitions, ref StarState state)
    {
        var maxStar = 0.0;
        state.Scale = 1.0;
        for (var i = 0; i < state.DefCount; ++i)
        {
            var definition = definitions[i];
            if (!IsStarDefinition(definition, state.Final))
            {
                continue;
            }

            ++state.StarCount;

            // One means: not yet resolved in phase 3.
            definition.MeasureSize = 1.0;
            if (definition.UserSize.Value > maxStar)
            {
                maxStar = definition.UserSize.Value;
            }
        }

        if (double.IsPositiveInfinity(maxStar))
        {
            // A negative scale means that one or more of the weights is infinite.
            state.Scale = -1.0;
        }
        else if (state.StarCount > 0)
        {
            // Scale the weights by a power of two, which keeps their precision, when summing them could overflow.
            var power = Math.Floor(Math.Log(double.MaxValue / maxStar / state.StarCount, LogBase));
            if (power < 0.0)
            {
                state.Scale = Math.Pow(LogBase, power - ScaleParanoia);
            }
        }
    }

    /// <summary>
    /// Phase 2: totals the star weights and the space the other definitions take, and lists the star definitions that have a minimum
    /// (first half of the scratch array) or a finite maximum (second half) with the ratio of their weight to it.
    /// </summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void CollectStarRatios(DefinitionBase[] definitions, DefinitionBase[] tempDefinitions, ref StarState state)
    {
        state.TotalStarWeight = 0.0;
        state.TakenSize = 0.0;
        state.MinCount = 0;
        state.MaxCount = 0;
        for (var i = 0; i < state.DefCount; ++i)
        {
            var definition = definitions[i];
            if (IsStarDefinition(definition, state.Final))
            {
                CollectStarRatio(definition, tempDefinitions, ref state);
            }
            else if (state.Final)
            {
                state.TakenSize += SizeNonStarForArrange(definition);
            }
            else
            {
                state.TakenSize += definition.SizeType == LayoutTimeSizeType.Auto ? definition.MinSize : definition.MeasureSize;
            }
        }
    }

    /// <summary>Totals one star definition and lists it by its minimum and maximum ratio.</summary>
    /// <param name="definition">The star definition.</param>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void CollectStarRatio(DefinitionBase definition, DefinitionBase[] tempDefinitions, ref StarState state)
    {
        if (definition.MeasureSize < 0.0)
        {
            // Already resolved.
            state.TakenSize += -definition.MeasureSize;
            return;
        }

        var starWeight = StarWeight(definition, state.Scale);
        state.TotalStarWeight += starWeight;
        var minSize = state.Final ? definition.MinSizeForArrange : definition.MinSize;
        if (minSize > 0.0)
        {
            // The ratio with the minimum is stored in the measure size for now.
            tempDefinitions[state.MinCount] = definition;
            state.MinCount++;
            definition.MeasureSize = starWeight / minSize;
        }

        var effectiveMaxSize = Math.Max(minSize, definition.UserMaxSize);
        if (double.IsPositiveInfinity(effectiveMaxSize))
        {
            return;
        }

        // The ratio with the maximum is stored in the size cache for now.
        tempDefinitions[state.DefCount + state.MaxCount] = definition;
        state.MaxCount++;
        definition.SizeCache = starWeight / effectiveMaxSize;
    }

    /// <summary>Sizes a definition that is not a star definition for the arrange pass, which stores the size in the size cache.</summary>
    /// <param name="definition">The definition.</param>
    /// <returns>The size the definition takes.</returns>
    private static double SizeNonStarForArrange(DefinitionBase definition)
    {
        var userSize = definition.UserSize.GridUnitType switch
        {
            GridUnitType.Pixel => definition.UserSize.Value,
            GridUnitType.Auto => definition.MinSizeForArrange,
            _ => 0D,
        };

        // A shared definition is not squishy: it must not be sized differently by grids that receive different final sizes.
        var userMaxSize = definition.IsShared ? userSize : definition.UserMaxSize;
        definition.SizeCache = Math.Max(definition.MinSizeForArrange, Math.Min(userSize, userMaxSize));
        return definition.SizeCache;
    }

    /// <summary>Phase 3: resolves the star definitions whose proportional size is too big or too small, the one with the greatest discrepancy first.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void ResolveConstrainedStars(DefinitionBase[] definitions, DefinitionBase[] tempDefinitions, ref StarState state)
    {
        state.MinCountPhase2 = state.MinCount;
        state.MaxCountPhase2 = state.MaxCount;
        var takenStarWeight = 0.0;
        var remainingAvailableSize = state.AvailableSize - state.TakenSize;
        var remainingStarWeight = state.TotalStarWeight - takenStarWeight;
        tempDefinitions.AsSpan(0, state.MinCount).Sort(MinRatioComparer);
        tempDefinitions.AsSpan(state.DefCount, state.MaxCount).Sort(MaxRatioComparer);
        while (state.MinCount + state.MaxCount > 0 && remainingAvailableSize > 0.0)
        {
            // Subtracting nearly equal weights loses precision: recompute the total from the definitions that are left.
            if (remainingStarWeight < state.TotalStarWeight * StarFactor)
            {
                takenStarWeight = 0.0;
                state.TotalStarWeight = TotalUnresolvedWeight(definitions, ref state);
                remainingStarWeight = state.TotalStarWeight - takenStarWeight;
            }

            var minRatio = state.MinCount > 0 ? tempDefinitions[state.MinCount - 1].MeasureSize : double.PositiveInfinity;
            var maxRatio = state.MaxCount > 0 ? tempDefinitions[state.DefCount + state.MaxCount - 1].SizeCache : -1.0;
            var chooseMin = Choose(minRatio, maxRatio, remainingStarWeight / remainingAvailableSize);

            // No definition is chosen when the proportion conflicts with no minimum or maximum: continue with phase 4.
            if (chooseMin is null)
            {
                break;
            }

            var resolvedDefinition = TakeConstrainedDefinition(tempDefinitions, chooseMin.Value, ref state, out var resolvedSize);

            // A definition resolved in phase 3 stores the negative of its size in the measure size to tell it from a pending one.
            state.TakenSize += resolvedSize;
            resolvedDefinition.MeasureSize = -resolvedSize;
            takenStarWeight += StarWeight(resolvedDefinition, state.Scale);
            --state.StarCount;
            remainingAvailableSize = state.AvailableSize - state.TakenSize;
            remainingStarWeight = state.TotalStarWeight - takenStarWeight;
            DropResolvedCandidates(tempDefinitions, ref state);
        }
    }

    /// <summary>Totals the weights of the star definitions that are not resolved yet.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="state">The state of the distribution.</param>
    /// <returns>The total weight.</returns>
    private static double TotalUnresolvedWeight(DefinitionBase[] definitions, ref StarState state)
    {
        var total = 0.0;
        for (var i = 0; i < state.DefCount; ++i)
        {
            var definition = definitions[i];
            if (IsStarDefinition(definition, state.Final) && definition.MeasureSize > 0.0)
            {
                total += StarWeight(definition, state.Scale);
            }
        }

        return total;
    }

    /// <summary>Takes the chosen definition off the end of its list.</summary>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="chooseMin">Whether the definition is the last one of the minimum list, otherwise of the maximum list.</param>
    /// <param name="state">The state of the distribution.</param>
    /// <param name="resolvedSize">The size the definition resolves to.</param>
    /// <returns>The definition.</returns>
    private static DefinitionBase TakeConstrainedDefinition(DefinitionBase[] tempDefinitions, bool chooseMin, ref StarState state, out double resolvedSize)
    {
        if (chooseMin)
        {
            var definition = tempDefinitions[state.MinCount - 1];
            resolvedSize = state.Final ? definition.MinSizeForArrange : definition.MinSize;
            --state.MinCount;
            return definition;
        }

        var maxDefinition = tempDefinitions[state.DefCount + state.MaxCount - 1];
        resolvedSize = Math.Max(state.Final ? maxDefinition.MinSizeForArrange : maxDefinition.MinSize, maxDefinition.UserMaxSize);
        --state.MaxCount;
        return maxDefinition;
    }

    /// <summary>Removes the definitions that have been resolved from the ends of both lists; a definition can appear in both.</summary>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void DropResolvedCandidates(DefinitionBase[] tempDefinitions, ref StarState state)
    {
        while (state.MinCount > 0 && tempDefinitions[state.MinCount - 1].MeasureSize < 0.0)
        {
            --state.MinCount;
            tempDefinitions[state.MinCount] = null;
        }

        while (state.MaxCount > 0 && tempDefinitions[state.DefCount + state.MaxCount - 1].MeasureSize < 0.0)
        {
            --state.MaxCount;
            tempDefinitions[state.DefCount + state.MaxCount] = null;
        }
    }

    /// <summary>
    /// Decides whether to run phases 2 and 3 again: when no star definition is left and space remains, the definitions that were
    /// resolved to their minimum can grow; when too much space was allocated, the definitions that were resolved to their maximum can shrink.
    /// </summary>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    /// <returns>Whether a definition was reopened.</returns>
    private static bool ShouldRepeatConstrainedStars(DefinitionBase[] tempDefinitions, ref StarState state)
    {
        var runPhase2And3 = false;
        if (state.Final && state.TakenSize < state.AvailableSize)
        {
            AbsorbRoundingGap(tempDefinitions, ref state);
        }

        if (state.StarCount == 0 && state.TakenSize < state.AvailableSize)
        {
            for (var i = state.MinCount; i < state.MinCountPhase2; ++i)
            {
                runPhase2And3 |= Reopen(tempDefinitions[i], ref state);
            }
        }

        if (state.TakenSize > state.AvailableSize)
        {
            for (var i = state.MaxCount; i < state.MaxCountPhase2; ++i)
            {
                runPhase2And3 |= Reopen(tempDefinitions[state.DefCount + i], ref state);
            }
        }

        return runPhase2And3;
    }

    /// <summary>Gives a very small remaining size (about 2.2204460492503131e-016) to the smallest definition that was resolved to its minimum.</summary>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void AbsorbRoundingGap(DefinitionBase[] tempDefinitions, ref StarState state)
    {
        if (!DefinitionBase.AreClose(state.TakenSize, state.AvailableSize) || state.MinCountPhase2 <= 0)
        {
            return;
        }

        tempDefinitions[state.MinCountPhase2 - 1].MeasureSize -= state.AvailableSize - state.TakenSize;
        state.TakenSize = state.AvailableSize;
    }

    /// <summary>Marks a resolved star definition as not yet resolved.</summary>
    /// <param name="definition">The definition; null when it was dropped from the list.</param>
    /// <param name="state">The state of the distribution.</param>
    /// <returns>Whether a definition was reopened.</returns>
    private static bool Reopen(DefinitionBase definition, ref StarState state)
    {
        if (definition is null)
        {
            return false;
        }

        definition.MeasureSize = 1.0;
        ++state.StarCount;
        return true;
    }

    /// <summary>Phase 4: shares the remaining space between the unresolved star definitions by weight, in increasing order of weight for minimal loss of precision.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="tempDefinitions">The scratch array.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void DistributeRemainingStars(DefinitionBase[] definitions, DefinitionBase[] tempDefinitions, ref StarState state)
    {
        state.StarCount = 0;
        for (var i = 0; i < state.DefCount; ++i)
        {
            var definition = definitions[i];
            if (!IsStarDefinition(definition, state.Final))
            {
                continue;
            }

            if (definition.MeasureSize < 0.0)
            {
                // This definition was resolved in phase 3.
                if (state.Final)
                {
                    definition.SizeCache = -definition.MeasureSize;
                }
                else
                {
                    definition.MeasureSize = -definition.MeasureSize;
                }

                continue;
            }

            // This definition needs resolution: add it to the list, sorted by weight.
            tempDefinitions[state.StarCount] = definition;
            state.StarCount++;
            definition.MeasureSize = StarWeight(definition, state.Scale);
        }

        if (state.StarCount <= 0)
        {
            return;
        }

        tempDefinitions.AsSpan(0, state.StarCount).Sort(StarWeightComparer);
        var totalStarWeight = 0.0;
        for (var i = 0; i < state.StarCount; ++i)
        {
            totalStarWeight += tempDefinitions[i].MeasureSize;
            tempDefinitions[i].SizeCache = totalStarWeight;
        }

        // Resolve the definitions in decreasing order of weight.
        for (var i = state.StarCount - 1; i >= 0; --i)
        {
            ResolveLastStar(tempDefinitions[i], ref state);
        }
    }

    /// <summary>Resolves one definition from the remaining space and its share of the weight that is left.</summary>
    /// <param name="definition">The definition.</param>
    /// <param name="state">The state of the distribution.</param>
    private static void ResolveLastStar(DefinitionBase definition, ref StarState state)
    {
        var resolvedSize = definition.MeasureSize > 0.0
            ? Math.Max(state.AvailableSize - state.TakenSize, 0.0) * (definition.MeasureSize / definition.SizeCache)
            : 0.0;

        // The minimum and the maximum should have no effect by now, but just in case.
        resolvedSize = Math.Min(resolvedSize, definition.UserMaxSize);
        resolvedSize = Math.Max(state.Final ? definition.MinSizeForArrange : definition.MinSize, resolvedSize);

        // The raw sizes update the taken size, so that the proportions are computed in the same terms as in phase 3.
        state.TakenSize += resolvedSize;
        if (state.Final)
        {
            definition.SizeCache = resolvedSize;
        }
        else
        {
            definition.MeasureSize = resolvedSize;
        }
    }

    /// <summary>Gets whether a definition is a star definition for the pass.</summary>
    /// <param name="definition">The definition.</param>
    /// <param name="final">Whether this is the arrange pass, which goes by the length of the user; the measure pass goes by the layout time type.</param>
    /// <returns>Whether the definition is a star definition.</returns>
    private static bool IsStarDefinition(DefinitionBase definition, bool final) =>
        final ? definition.UserSize.IsStar : definition.SizeType == LayoutTimeSizeType.Star;

    /// <summary>
    /// Chooses the ratio with the maximum discrepancy from the current proportion: true when the proportion fails a minimum but no maximum, or
    /// the minimum has the higher discrepancy; false for the maximum likewise; null when the proportion fails neither.
    /// </summary>
    /// <param name="minRatio">The ratio of the weight to the minimum.</param>
    /// <param name="maxRatio">The ratio of the weight to the maximum.</param>
    /// <param name="proportion">The ratio of the remaining weight to the remaining space.</param>
    /// <returns>The choice.</returns>
    private static bool? Choose(double minRatio, double maxRatio, double proportion)
    {
        if (minRatio < proportion)
        {
            return !(maxRatio > proportion) || ChooseByDiscrepancy(minRatio, maxRatio, proportion);
        }

        return maxRatio > proportion ? false : null;
    }

    /// <summary>Gets whether the minimum ratio has the higher discrepancy when the proportion fails both a minimum and a maximum.</summary>
    /// <param name="minRatio">The ratio of the weight to the minimum.</param>
    /// <param name="maxRatio">The ratio of the weight to the maximum.</param>
    /// <param name="proportion">The ratio of the remaining weight to the remaining space.</param>
    /// <returns>Whether proportion / minRatio is bigger than maxRatio / proportion.</returns>
    private static bool ChooseByDiscrepancy(double minRatio, double maxRatio, double proportion)
    {
        // The comparison avoids floating-point overflow, underflow and division by zero.
        var minPower = Math.Floor(Math.Log(minRatio, LogBase));
        var maxPower = Math.Floor(Math.Log(maxRatio, LogBase));
        var f = Math.Pow(LogBase, Math.Floor((minPower + maxPower) / LogBase));
        return (proportion / f) * (proportion / f) > (minRatio / f) * (maxRatio / f);
    }

    /// <summary>Gets the star weight, adjusted for the scale of phase 1.</summary>
    /// <param name="definition">The definition.</param>
    /// <param name="scale">The scale; negative when a weight is infinite.</param>
    /// <returns>The weight.</returns>
    private static double StarWeight(DefinitionBase definition, double scale)
    {
        if (scale < 0.0)
        {
            // When a weight is infinite, the infinite definitions share the space equally and the others get nothing.
            return double.IsPositiveInfinity(definition.UserSize.Value) ? 1.0 : 0.0;
        }

        return definition.UserSize.Value * scale;
    }

    /// <summary>Orders definitions by descending measure size.</summary>
    /// <param name="x">The first definition.</param>
    /// <param name="y">The second definition.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int CompareMinRatio(DefinitionBase x, DefinitionBase y) => y.MeasureSize.CompareTo(x.MeasureSize);

    /// <summary>Orders definitions by ascending size cache.</summary>
    /// <param name="x">The first definition.</param>
    /// <param name="y">The second definition.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int CompareMaxRatio(DefinitionBase x, DefinitionBase y) => x.SizeCache.CompareTo(y.SizeCache);

    /// <summary>Orders definitions by ascending measure size.</summary>
    /// <param name="x">The first definition.</param>
    /// <param name="y">The second definition.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int CompareStarWeight(DefinitionBase x, DefinitionBase y) => x.MeasureSize.CompareTo(y.MeasureSize);

    /// <summary>Resolves the star definitions of an array for the available size.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="availableSize">The size that is available to all definitions.</param>
    private void ResolveStar(DefinitionBase[] definitions, double availableSize) => ResolveStars(definitions, availableSize, false);

    /// <summary>
    /// Resolves the star definitions of an array: phase 1 scales the weights, phase 2 totals the weights and the space the other definitions
    /// take, phase 3 resolves the definitions whose proportional size is too big or too small, and phase 4 shares the rest by weight.
    /// </summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="availableSize">The size that is available to all definitions.</param>
    /// <param name="final">Whether this is the arrange pass, which distributes with the arrange minimum and keeps the result in the size cache.</param>
    private void ResolveStars(DefinitionBase[] definitions, double availableSize, bool final)
    {
        var tempDefinitions = TempDefinitions;
        var state = new StarState { DefCount = definitions.Length, AvailableSize = availableSize, Final = final };
        PrepareStarWeights(definitions, ref state);

        // Phases 2 and 3 normally run once. Unusual combinations of weights and constraints can defeat them, then they repeat.
        for (var runPhase2And3 = true; runPhase2And3;)
        {
            CollectStarRatios(definitions, tempDefinitions, ref state);
            ResolveConstrainedStars(definitions, tempDefinitions, ref state);
            runPhase2And3 = ShouldRepeatConstrainedStars(tempDefinitions, ref state);
        }

        DistributeRemainingStars(definitions, tempDefinitions, ref state);
    }

    /// <summary>The state of one distribution of star definitions.</summary>
    private struct StarState
    {
        /// <summary>Gets or sets the number of definitions.</summary>
        internal int DefCount { get; set; }

        /// <summary>Gets or sets the number of definitions left in the minimum list.</summary>
        internal int MinCount { get; set; }

        /// <summary>Gets or sets the number of definitions left in the maximum list.</summary>
        internal int MaxCount { get; set; }

        /// <summary>Gets or sets the number of definitions in the minimum list after phase 2.</summary>
        internal int MinCountPhase2 { get; set; }

        /// <summary>Gets or sets the number of definitions in the maximum list after phase 2.</summary>
        internal int MaxCountPhase2 { get; set; }

        /// <summary>Gets or sets the number of unresolved star definitions.</summary>
        internal int StarCount { get; set; }

        /// <summary>Gets or sets the space the resolved definitions take.</summary>
        internal double TakenSize { get; set; }

        /// <summary>Gets or sets the total weight of the unresolved star definitions.</summary>
        internal double TotalStarWeight { get; set; }

        /// <summary>Gets or sets the scale of the weights; negative when a weight is infinite.</summary>
        internal double Scale { get; set; }

        /// <summary>Gets or sets the space that is available to all definitions.</summary>
        internal double AvailableSize { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the arrange pass.</summary>
        internal bool Final { get; set; }
    }
}
