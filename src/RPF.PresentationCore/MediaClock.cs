// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Runs a source-bearing media timeline as an independent leaf clock.</summary>
/// <remarks>This clock implements leaf timing; provider/audio slip synchronization is not yet available.</remarks>
public class MediaClock : Clock
{
    /// <summary>Initializes a new instance of the <see cref="MediaClock"/> class.</summary>
    /// <param name="media">The source-bearing timeline.</param>
    protected internal MediaClock(MediaTimeline media)
        : base(media)
    {
    }

    /// <summary>Gets the immutable media description.</summary>
    public new MediaTimeline Timeline => (MediaTimeline)base.Timeline;

    /// <inheritdoc/>
    protected override bool GetCanSlip() => false;

    /// <inheritdoc/>
    [Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override TimeSpan GetCurrentTimeCore() => base.GetCurrentTimeCore();

    /// <inheritdoc/>
    [Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override void DiscontinuousTimeMovement() => base.DiscontinuousTimeMovement();

    /// <inheritdoc/>
    [Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override void SpeedChanged() => base.SpeedChanged();

    /// <inheritdoc/>
    [Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares this protected MediaClock override; " +
            "independent leaf timing currently delegates to the genuine base clock protocol.")]
    protected override void Stopped() => base.Stopped();
}
