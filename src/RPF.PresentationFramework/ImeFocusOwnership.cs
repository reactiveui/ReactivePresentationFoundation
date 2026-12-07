// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation;

/// <summary>Tracks the latest editor to report input state to each native host.</summary>
internal static class ImeFocusOwnership
{
    /// <summary>Associates ownership generations with hosts without extending their lifetime.</summary>
    private static readonly ConditionalWeakTable<ITextInputWindowHost, Generation> Generations = new();

    /// <summary>Records a new report and returns its ownership generation.</summary>
    /// <param name="host">The host receiving the input state.</param>
    /// <returns>The generation of the report.</returns>
    internal static long Acquire(ITextInputWindowHost host) => Generations.GetValue(host, static _ => new()).Acquire();

    /// <summary>Disables input only if a later report has not superseded this owner.</summary>
    /// <param name="host">The host to release, if one was acquired.</param>
    /// <param name="generation">The generation obtained when input was reported.</param>
    internal static void Release(ITextInputWindowHost? host, long generation)
    {
        if (host is not null && Generations.TryGetValue(host, out var state) && state.Release(generation))
        {
            host.SetTextInputEnabled(false, TextInputPurpose.Normal);
        }
    }

    /// <summary>Retains an earlier focus-cleanup failure alongside a later one.</summary>
    /// <param name="previous">The earlier failure, if any.</param>
    /// <param name="next">The newly observed failure.</param>
    /// <returns>The failure to report after cleanup finishes.</returns>
    internal static Exception CombineFailure(Exception? previous, Exception next) => previous is null ? next : new AggregateException(previous, next);

    /// <summary>Releases a host and retains any error with an earlier failure.</summary>
    /// <param name="host">The host to release.</param>
    /// <param name="generation">The generation of the old owner.</param>
    /// <param name="failure">An earlier failure, if any.</param>
    /// <returns>The combined failure, if any.</returns>
    internal static Exception? ReleaseAndCapture(ITextInputWindowHost? host, long generation, Exception? failure)
    {
        try
        {
            Release(host, generation);
        }
        catch (Exception exception)
        {
            return CombineFailure(failure, exception);
        }

        return failure;
    }

    /// <summary>Stores the generation associated with a native host.</summary>
    private sealed class Generation
    {
        /// <summary>The most recent generation.</summary>
        private long _value;

        /// <summary>Records a new owner.</summary>
        /// <returns>The new generation.</returns>
        internal long Acquire() => Interlocked.Increment(ref _value);

        /// <summary>Releases the specified owner if it is still current.</summary>
        /// <param name="generation">The generation to release.</param>
        /// <returns>Whether the owner was released.</returns>
        internal bool Release(long generation) => Interlocked.CompareExchange(ref _value, unchecked(generation + 1), generation) == generation;
    }
}
