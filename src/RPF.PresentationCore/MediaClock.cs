// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Runs a source-bearing media timeline as an independent leaf clock.</summary>
/// <remarks>
/// This clock drives the source and transport requests of its player using leaf timing. Actual provider acknowledgements remain separate.
/// The clock slips as WPF's sync slip does: while the player plays it advances by the progress of the player position, and it holds while the provider reports buffering.
/// </remarks>
public class MediaClock : Clock
{
    /// <summary>Fences actual begins and seeks independently of ordinary animation ticks.</summary>
    private ulong _discontinuityVersion;

    /// <summary>Tracks weak actual playback associations without rooting players from a retained clock.</summary>
    private List<WeakReference<MediaClockBinding>>? _bindings;

    /// <summary>Initializes a new instance of the <see cref="MediaClock"/> class.</summary>
    /// <param name="media">The source-bearing timeline.</param>
    protected internal MediaClock(MediaTimeline media)
        : base(media)
    {
    }

    /// <summary>Gets the immutable media description.</summary>
    public new MediaTimeline Timeline => (MediaTimeline)base.Timeline;

    /// <summary>Gets the actual begin/seek revision used to avoid native seeks on ordinary ticks.</summary>
    internal ulong DiscontinuityVersion
    {
        get
        {
            VerifyAccess();
            return _discontinuityVersion;
        }
    }

    /// <summary>Gets genuine currently associated player metadata, or Automatic when none is known.</summary>
    internal Duration BoundNaturalDuration
    {
        get
        {
            VerifyAccess();
            return GetBoundNaturalDuration();
        }
    }

    /// <summary>Registers a weak actual player association on the genuine clock owner.</summary>
    /// <param name="binding">The owner-validated playback association.</param>
    internal void RegisterBinding(MediaClockBinding binding)
    {
        VerifyAccess();
        _bindings ??= [];
        _bindings.Add(new(binding));
    }

    /// <summary>Removes obsolete actual player associations without touching independent native frame leases.</summary>
    /// <param name="binding">The retired association.</param>
    internal void UnregisterBinding(MediaClockBinding binding)
    {
        VerifyAccess();
        if (_bindings is null)
        {
            return;
        }

        for (var index = _bindings.Count - 1; index >= 0; index--)
        {
            if (!_bindings[index].TryGetTarget(out var current) || ReferenceEquals(current, binding))
            {
                _bindings.RemoveAt(index);
            }
        }
    }

    /// <inheritdoc/>
    internal override double ApplySlip(double advanceTicks)
    {
        if (_bindings is null)
        {
            return advanceTicks;
        }

        for (var index = _bindings.Count - 1; index >= 0; index--)
        {
            if (_bindings[index].TryGetTarget(out var binding))
            {
                return binding.ApplySlip(advanceTicks);
            }
        }

        return advanceTicks;
    }

    /// <inheritdoc/>
    protected override bool GetCanSlip() => true;

    /// <inheritdoc/>
    protected override TimeSpan GetCurrentTimeCore() => TryGetPlayerPosition(out var position) ? position : base.GetCurrentTimeCore();

    /// <inheritdoc/>
    protected override void DiscontinuousTimeMovement()
    {
        _discontinuityVersion = unchecked(_discontinuityVersion + 1);
        base.DiscontinuousTimeMovement();
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override void SpeedChanged() => base.SpeedChanged();

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override void Stopped() => base.Stopped();

    /// <summary>Reads the position of the associated player, as WPF's media clock does.</summary>
    /// <param name="position">The player position.</param>
    /// <returns>Whether an opened player is associated.</returns>
    private bool TryGetPlayerPosition(out TimeSpan position)
    {
        position = TimeSpan.Zero;
        if (_bindings is null)
        {
            return false;
        }

        for (var index = _bindings.Count - 1; index >= 0; index--)
        {
            if (_bindings[index].TryGetTarget(out var binding) && binding.TryGetPlayerPosition(out position))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the original reverse-index weak association query without invalidating enumeration during pruning.</summary>
    /// <returns>Actual accepted associated metadata, or Automatic.</returns>
    private Duration GetBoundNaturalDuration()
    {
        if (_bindings is null)
        {
            return Duration.Automatic;
        }

        for (var index = _bindings.Count - 1; index >= 0; index--)
        {
            if (index >= _bindings.Count)
            {
                continue;
            }

            if (_bindings[index].TryGetTarget(out var binding) && binding.TryGetNaturalDuration(out var duration))
            {
                return duration;
            }
        }

        return Duration.Automatic;
    }
}
