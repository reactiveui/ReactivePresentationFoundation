// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Retains a bounded number of exclusively leased feature shapers for process-lifetime faces.</summary>
/// <param name="capacity">The maximum number of idle shapers to retain.</param>
internal sealed class SkiaFeatureShaperPool(int capacity)
{
    /// <summary>Synchronizes the idle shaper collection.</summary>
    private readonly FontCacheLock _gate = new();

    /// <summary>Stores idle shapers by the identity of their process-lifetime typeface.</summary>
    private readonly Dictionary<SKTypeface, Stack<SkiaFeatureShaper>> _idle = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Tracks retained shapers across all faces.</summary>
    private int _retainedCount;

    /// <summary>Shapes with a shaper used by only this caller for the duration of the operation.</summary>
    /// <param name="buffer">The unshaped caller-owned buffer.</param>
    /// <param name="font">The caller-owned font.</param>
    /// <param name="features">The OpenType features.</param>
    /// <param name="canReuse">Whether the font face has process-lifetime ownership.</param>
    /// <returns>The shaped managed result.</returns>
    internal SkiaSharp.HarfBuzz.SKShaper.Result Shape(HarfBuzzSharp.Buffer buffer, SKFont font, HarfBuzzSharp.Feature[] features, bool canReuse)
    {
        var face = font.Typeface;
        var shaper = canReuse ? Lease(face) : null;
        shaper ??= new(face);
        var completed = false;
        try
        {
            var result = shaper.Shape(buffer, font, features);
            completed = true;
            return result;
        }
        finally
        {
            Return(face, shaper, canReuse && completed);
        }
    }

    /// <summary>Takes an idle shaper of a face.</summary>
    /// <param name="face">The face.</param>
    /// <returns>The shaper, or null when none is idle.</returns>
    private SkiaFeatureShaper? Lease(SKTypeface face)
    {
        lock (_gate)
        {
            if (!_idle.TryGetValue(face, out var available))
            {
                return null;
            }

            var shaper = available.Pop();
            _retainedCount--;
            if (available.Count == 0)
            {
                _ = _idle.Remove(face);
            }

            return shaper;
        }
    }

    /// <summary>Retains an eligible idle shaper or disposes it when the pool is full.</summary>
    /// <param name="face">The process-lifetime face used by the shaper.</param>
    /// <param name="shaper">The returned exclusive lease.</param>
    /// <param name="canReuse">Whether the face can safely be retained.</param>
    private void Return(SKTypeface face, SkiaFeatureShaper shaper, bool canReuse)
    {
        lock (_gate)
        {
            if (canReuse && _retainedCount < capacity)
            {
                ref var available = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_idle, face, out _);
                available ??= new();
                available.Push(shaper);
                _retainedCount++;
                return;
            }
        }

        shaper.Dispose();
    }
}
