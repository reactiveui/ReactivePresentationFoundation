// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes a media URI and independent leaf timing.</summary>
/// <remarks>Unknown source duration remains Automatic until genuine bound metadata resolves it. Forward transport binding does not implement audio slip synchronization.</remarks>
public class MediaTimeline : Timeline, IUriContext
{
    /// <summary>Identifies the source URI.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(Uri), typeof(MediaTimeline));

    /// <summary>The immutable absolute base URI copied with timeline descriptions.</summary>
    private Uri? _baseUri;

    /// <summary>Initializes a new instance of the <see cref="MediaTimeline"/> class.</summary>
    public MediaTimeline()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MediaTimeline"/> class.</summary>
    /// <param name="beginTime">The activation delay.</param>
    public MediaTimeline(TimeSpan? beginTime)
        : base(beginTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MediaTimeline"/> class.</summary>
    /// <param name="source">The source URI.</param>
    public MediaTimeline(Uri source) => Source = source;

    /// <summary>Initializes a new instance of the <see cref="MediaTimeline"/> class.</summary>
    /// <param name="beginTime">The activation delay.</param>
    /// <param name="duration">One forward iteration duration.</param>
    public MediaTimeline(TimeSpan? beginTime, Duration duration)
        : base(beginTime, duration)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MediaTimeline"/> class.</summary>
    /// <param name="beginTime">The activation delay.</param>
    /// <param name="duration">One forward iteration duration.</param>
    /// <param name="repeatBehavior">Iteration repetition.</param>
    public MediaTimeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : base(beginTime, duration, repeatBehavior)
    {
    }

    /// <summary>Gets or sets the source URI.</summary>
    public Uri? Source
    {
        get => (Uri?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc/>
    Uri? IUriContext.BaseUri
    {
        get
        {
            ReadPreamble();
            return _baseUri;
        }

        set
        {
            WritePreamble();
            if (value?.IsAbsoluteUri == false)
            {
                throw new ArgumentException("BaseUri must be absolute.", nameof(value));
            }

            _baseUri = value;
            WritePostscript();
        }
    }

    /// <summary>Creates a controllable source-bearing leaf clock.</summary>
    /// <returns>The newly scheduled clock.</returns>
    public new MediaClock CreateClock() => (MediaClock)base.CreateClock();

    /// <summary>Creates a mutable clone without running transport.</summary>
    /// <returns>The mutable source description.</returns>
    public new MediaTimeline Clone() => (MediaTimeline)base.Clone();

    /// <summary>Creates a mutable clone of current effective values.</summary>
    /// <returns>The mutable source description.</returns>
    public new MediaTimeline CloneCurrentValue() => (MediaTimeline)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString()
    {
        ReadPreamble();
        return Source?.ToString() ?? nameof(MediaTimeline);
    }

    /// <inheritdoc/>
    protected internal override Clock AllocateClock() => new MediaClock(this);

    /// <inheritdoc/>
#nullable disable annotations
    protected override Freezable CreateInstanceCore()
#nullable restore annotations
        => new MediaTimeline();

    /// <inheritdoc/>
    protected override Duration GetNaturalDurationCore(Clock clock) => clock is MediaClock media ? media.BoundNaturalDuration : Duration.Automatic;

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1181",
        Justification = "The public WPF API inventory declares MediaTimeline.FreezeCore; " +
            "a source description freezes through the genuine base timeline graph protocol.")]
    protected override bool FreezeCore(bool isChecking) => base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        _baseUri = ((MediaTimeline)sourceFreezable)._baseUri;
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        _baseUri = ((MediaTimeline)sourceFreezable)._baseUri;
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "The WPF MediaTimeline reference declares this override parameter as source, differing from Freezable; named-argument source compatibility requires that spelling.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "The WPF MediaTimeline reference declares this override parameter as source, differing from Freezable; named-argument source compatibility requires that spelling.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        _baseUri = ((MediaTimeline)source)._baseUri;
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "The WPF MediaTimeline reference declares this override parameter as source, differing from Freezable; named-argument source compatibility requires that spelling.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "The WPF MediaTimeline reference declares this override parameter as source, differing from Freezable; named-argument source compatibility requires that spelling.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        _baseUri = ((MediaTimeline)source)._baseUri;
    }
}
