// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides drawing visual behavior.</summary>
public partial class DrawingVisual : ContainerVisual
{
    /// <summary>The successfully published retained source subscriptions.</summary>
    private List<Action> _detach = [];

    /// <summary>Stores the successfully published drawing.</summary>
    private IReadOnlyList<DrawCommand> _drawing = [];

    /// <summary>Stores the successfully published retained ink regions.</summary>
    private IReadOnlyList<DrawingInkRegion> _inkRegions = [];

    /// <summary>Stores the union of successfully published retained ink.</summary>
    private Rect _contentBounds = Rect.Empty;

    /// <summary>Gets a mutable drawing tree representing the last completed local drawing.</summary>
    /// <remarks>Drawing nodes are independent of retained content; referenced drawing resources remain shared.</remarks>
#nullable disable annotations
    public DrawingGroup Drawing => VisualTreeHelper.GetDrawing(this);
#nullable restore annotations

    /// <summary>Gets the retained local ink without re-entering the inherited bounds getter.</summary>
    internal Rect RetainedContentBounds
    {
        get
        {
            VerifyAccess();
            return _contentBounds;
        }
    }

    /// <summary>Gets the last successfully published commands without rendering the visual.</summary>
    internal IReadOnlyList<DrawCommand> RetainedDrawingCommands => _drawing;

    /// <summary>Opens a drawing transaction that commits when its context closes.</summary>
    /// <returns>The context whose retained commands replace the previous drawing after validation.</returns>
    public DrawingContext RenderOpen()
    {
        VerifyVisualWriteAccess();
        return new RPF.Presentation.DrawingRecorder(CommitDrawing);
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name="context">The context value.</param>
    public override void RenderDrawing(DrawingContext context)
    {
        base.RenderDrawing(context);
        var drawing = _drawing;
        for (var index = 0; index < drawing.Count; index++)
        {
            context.Replay(drawing[index]);
        }
    }

    /// <summary>Checks every retained video owner before any observer or published drawing changes.</summary>
    /// <param name="commands">The proposed drawing commands.</param>
    private static void ValidateVideoOwners(IReadOnlyList<DrawCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is RPF.Presentation.OpacityDrawCommand opacity)
            {
                opacity.OpacityClock?.VerifyAccess();
            }

            if (command is ImageDrawCommand image)
            {
                image.RectangleClock?.VerifyAccess();
                continue;
            }

            if (command is not VideoDrawCommand video)
            {
                continue;
            }

            video.Player.VerifyAccess();
            video.RectangleClock?.VerifyAccess();
        }
    }

    /// <summary>Attempts every detach and preserves the first staging or cleanup failure.</summary>
    /// <param name="subscriptions">The observer removals owned by one drawing transaction.</param>
    /// <param name="failure">The first failure, if any.</param>
    private static void DetachSubscriptions(
        List<Action> subscriptions,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        foreach (var detach in subscriptions)
        {
            try
            {
                detach();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        subscriptions.Clear();
    }

    /// <summary>Invalidates a retained visual while its weak owner remains alive.</summary>
    /// <param name="owner">The weak retained owner.</param>
    private static void InvalidateRetainedVisual(WeakReference<DrawingVisual> owner)
    {
        if (!owner.TryGetTarget(out var visual))
        {
            return;
        }

        visual.InvalidateVisual();
    }

    /// <summary>Refreshes dynamic ink metadata while its weak owner remains alive.</summary>
    /// <param name="owner">The weak retained owner.</param>
    private static void RefreshRetainedVisualInk(WeakReference<DrawingVisual> owner)
    {
        if (!owner.TryGetTarget(out var visual))
        {
            return;
        }

        visual.RefreshInkAndInvalidate();
    }

    /// <summary>Stages one observer per retained player under rollback ownership.</summary>
    /// <param name="player">The retained player.</param>
    /// <param name="players">The distinct observed players.</param>
    /// <param name="changed">The weak owner callback.</param>
    /// <param name="subscriptions">The staged removal actions.</param>
    private static void StageRetainedPlayer(MediaPlayer player, HashSet<MediaPlayer> players, EventHandler changed, List<Action> subscriptions)
    {
        if (player.IsFrozen || !players.Add(player))
        {
            return;
        }

        subscriptions.Add(() =>
        {
            if (player.IsFrozen)
            {
                return;
            }

            player.Changed -= changed;
        });
        player.Changed += changed;
    }

    /// <summary>Stages one observer per shared image or video clock under rollback ownership.</summary>
    /// <param name="clock">The optional destination clock.</param>
    /// <param name="clocks">The distinct observed clocks.</param>
    /// <param name="changed">The weak owner callback.</param>
    /// <param name="subscriptions">The staged removal actions.</param>
    private static void StageRetainedClock(AnimationClock? clock, HashSet<AnimationClock> clocks, EventHandler changed, List<Action> subscriptions)
    {
        if (clock is null || !clocks.Add(clock))
        {
            return;
        }

        subscriptions.Add(() => clock.CurrentTimeInvalidated -= changed);
        clock.CurrentTimeInvalidated += changed;
    }

    /// <summary>Publishes only a completely staged drawing and then retires the previous observer set.</summary>
    /// <param name="commands">The proposed retained drawing identities.</param>
    private void CommitDrawing(IReadOnlyList<DrawCommand> commands)
    {
        VerifyAccess();
        ValidateVideoOwners(commands);
        var (contentBounds, inkRegions) = BuildInkRegions(commands);
        var brushes = CollectRetainedBrushes(commands);
        var geometries = CollectRetainedGeometries(commands);
        var subscriptions = StageRetainedInvalidations(commands, brushes, geometries);
        var previous = _detach;
        _drawing = commands;
        _contentBounds = contentBounds;
        _inkRegions = inkRegions;
        _detach = subscriptions;
        InvalidateEmptyPrecompute();

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        DetachSubscriptions(previous, ref failure);
        try
        {
            InvalidateVisual();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Stages weak observers without changing published drawing or subscription ownership.</summary>
    /// <param name="commands">The proposed retained drawing commands.</param>
    /// <param name="brushes">The validated distinct paint resources.</param>
    /// <param name="geometries">The validated distinct geometry resources.</param>
    /// <returns>The staged observer removals, owned by the caller after successful return.</returns>
    private List<Action> StageRetainedInvalidations(
        IReadOnlyList<DrawCommand> commands,
        HashSet<Brush> brushes,
        HashSet<Freezable> geometries)
    {
        List<Action> subscriptions = [];
        HashSet<MediaPlayer> players = [with(comparer: ReferenceEqualityComparer.Instance)];
        HashSet<AnimationClock> clocks = [with(comparer: ReferenceEqualityComparer.Instance)];
        var weak = new WeakReference<DrawingVisual>(this);
        EventHandler changed = (_, _) => InvalidateRetainedVisual(weak);
        EventHandler clockChanged = (_, _) => RefreshRetainedVisualInk(weak);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            StageRetainedBrushInvalidations(brushes, subscriptions);
            StageRetainedGeometryInvalidations(geometries, subscriptions);
            foreach (var command in commands)
            {
                if (command is VideoDrawCommand video)
                {
                    StageRetainedPlayer(video.Player, players, changed, subscriptions);
                }

                var clock = command switch
                {
                    RPF.Presentation.OpacityDrawCommand opacity => opacity.OpacityClock,
                    ImageDrawCommand image => image.RectangleClock,
                    VideoDrawCommand movie => movie.RectangleClock,
                    _ => null,
                };
                StageRetainedClock(clock, clocks, clockChanged, subscriptions);
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (failure is not null)
        {
            DetachSubscriptions(subscriptions, ref failure);
        }

        failure?.Throw();
        return subscriptions;
    }
}
