// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Loads the script commands of one source in the background and turns them into lifecycle events as the playing position passes them.</summary>
internal sealed class AsfScriptCommandSource : IDisposable
{
    /// <summary>The most commands that wait for lifecycle capacity; later ones are dropped.</summary>
    private const int OutboxCapacity = 256;

    /// <summary>Cancels the background read.</summary>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>The background read of the commands.</summary>
    private readonly Task<AsfScriptCommand[]> _load;

    /// <summary>The events that wait for lifecycle capacity.</summary>
    private readonly Queue<MediaEvent> _outbox = new();

    /// <summary>The commands that became due in one poll; reused.</summary>
    private readonly List<AsfScriptCommand> _due = [];

    /// <summary>The timeline, once the background read has finished with commands.</summary>
    private AsfScriptCommandTimeline? _timeline;

    /// <summary>Whether the read finished and there is nothing to report.</summary>
    private bool _idle;

    /// <summary>Initializes a new instance of the <see cref="AsfScriptCommandSource"/> class and starts reading the header.</summary>
    /// <param name="source">The absolute local path or the http or https address.</param>
    internal AsfScriptCommandSource(string source) => _load = AsfScriptCommandReader.LoadAsync(source, _cancellation.Token);

    /// <inheritdoc/>
    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    /// <summary>Advances to the snapshot position and hands the due commands to the lifecycle channel.</summary>
    /// <param name="snapshot">The latest acknowledged snapshot.</param>
    /// <param name="writer">The lifecycle channel; commands that do not fit wait for the next poll.</param>
    internal void Poll(MediaSnapshot snapshot, ChannelWriter<MediaEvent> writer)
    {
        if (_idle)
        {
            return;
        }

        if (_timeline is null && !TryCreateTimeline())
        {
            return;
        }

        _due.Clear();
        _timeline!.Advance(snapshot.Traversal, snapshot.Position.Ticks, snapshot.State == MediaPlaybackState.Playing, _due);
        for (var index = 0; index < _due.Count && _outbox.Count < OutboxCapacity; index++)
        {
            _outbox.Enqueue(new(MediaEventKind.ScriptCommand, snapshot, null, _due[index].Type, _due[index].Parameter));
        }

        while (_outbox.TryPeek(out var next) && writer.TryWrite(next))
        {
            _ = _outbox.Dequeue();
        }
    }

    /// <summary>Takes the commands of the finished background read.</summary>
    /// <returns>Whether there are commands to report.</returns>
    private bool TryCreateTimeline()
    {
        if (!_load.IsCompleted)
        {
            return false;
        }

        var commands = _load.IsCompletedSuccessfully ? _load.Result : [];
        if (commands.Length == 0)
        {
            _idle = true;
            return false;
        }

        _timeline = new(commands);
        return true;
    }
}
