// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides drawing visual behavior.</summary>
public sealed partial class DrawingVisual : Visual
{
    /// <summary>The successfully published retained source subscriptions.</summary>
    private List<Action> _detach = [];

    /// <summary>Stores the successfully published drawing.</summary>
    private IReadOnlyList<DrawCommand> _drawing = [];

    /// <summary>Opens a drawing transaction that commits when its context closes.</summary>
    /// <returns>The context whose retained commands replace the previous drawing after validation.</returns>
    public DrawingContext RenderOpen()
    {
        VerifyAccess();
        return new(CommitDrawing);
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name="context">The context value.</param>
    public override void RenderDrawing(DrawingContext context)
    {
        base.RenderDrawing(context);
        foreach (var command in _drawing)
        {
            context.Replay(command);
        }
    }

    /// <summary>Checks every retained video owner before any observer or published drawing changes.</summary>
    /// <param name="commands">The proposed drawing commands.</param>
    private static void ValidateVideoOwners(IReadOnlyList<DrawCommand> commands)
    {
        foreach (var command in commands)
        {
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

    /// <summary>Publishes only a completely staged drawing and then retires the previous observer set.</summary>
    /// <param name="commands">The proposed retained drawing identities.</param>
    private void CommitDrawing(IReadOnlyList<DrawCommand> commands)
    {
        VerifyAccess();
        ValidateVideoOwners(commands);
        var brushes = CollectRetainedBrushes(commands);
        var subscriptions = StageRetainedInvalidations(commands, brushes);
        var previous = _detach;
        _drawing = commands;
        _detach = subscriptions;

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
    /// <returns>The staged observer removals, owned by the caller after successful return.</returns>
    private List<Action> StageRetainedInvalidations(IReadOnlyList<DrawCommand> commands, HashSet<Brush> brushes)
    {
        List<Action> subscriptions = [];
        HashSet<MediaPlayer> players = [with(comparer: ReferenceEqualityComparer.Instance)];
        HashSet<AnimationClock> clocks = [with(comparer: ReferenceEqualityComparer.Instance)];
        var weak = new WeakReference<DrawingVisual>(this);
        EventHandler changed = (_, _) =>
        {
            if (!weak.TryGetTarget(out var visual))
            {
                return;
            }

            visual.InvalidateVisual();
        };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            StageRetainedBrushInvalidations(brushes, subscriptions);
            foreach (var command in commands)
            {
                if (command is not VideoDrawCommand video)
                {
                    continue;
                }

                if (!video.Player.IsFrozen && players.Add(video.Player))
                {
                    subscriptions.Add(() =>
                    {
                        if (video.Player.IsFrozen)
                        {
                            return;
                        }

                        video.Player.Changed -= changed;
                    });
                    video.Player.Changed += changed;
                }

                if (video.RectangleClock is { } clock && clocks.Add(clock))
                {
                    subscriptions.Add(() => clock.CurrentTimeInvalidated -= changed);
                    clock.CurrentTimeInvalidated += changed;
                }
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
