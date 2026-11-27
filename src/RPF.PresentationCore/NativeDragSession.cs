// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Threading;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Runs a drag with the service of the operating system and blocks in a nested dispatcher frame until it ends.</summary>
internal sealed class NativeDragSession : INativeDragProgress
{
    /// <summary>Raises the events of the drag source.</summary>
    private readonly DragDropSource _source;

    /// <summary>The service that runs the drag.</summary>
    private readonly INativeDragSource _service;

    /// <summary>The nested frame that blocks the caller of the drag.</summary>
    private readonly DispatcherFrame _frame = new();

    /// <summary>The effect the drag returns.</summary>
    private DragDropEffects _result;

    /// <summary>Whether the drag has ended.</summary>
    private bool _ended;

    /// <summary>Initializes a new instance of the <see cref="NativeDragSession"/> class.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="service">The service that runs the drag.</param>
    private NativeDragSession(DependencyObject dragSource, INativeDragSource service)
    {
        _source = new(dragSource);
        _service = service;
    }

    /// <inheritdoc/>
    public void EffectChanged(DragDropEffects effect)
    {
        if (_ended)
        {
            return;
        }

        var keys = Mouse.LeftButton == MouseButtonState.Pressed ? DragDropKeyStates.LeftMouseButton : DragDropKeyStates.None;
        if (_source.QueryContinueDrag(false, keys) == DragAction.Cancel)
        {
            _service.Cancel();
            End(DragDropEffects.None);
            return;
        }

        _ = _source.GiveFeedback(effect);
    }

    /// <inheritdoc/>
    public DragAction QueryContinueDrag(bool escapePressed, DragDropKeyStates keyStates) =>
        _ended ? DragAction.Cancel : _source.QueryContinueDrag(escapePressed, keyStates);

    /// <inheritdoc/>
    public bool GiveFeedback(DragDropEffects effect) => _ended || _source.GiveFeedback(effect);

    /// <inheritdoc/>
    public void Completed(DragDropEffects effect) => End(effect);

    /// <inheritdoc/>
    public void Cancelled() => End(DragDropEffects.None);

    /// <summary>Runs a drag with the service of the operating system when the window of the source has one.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="data">The dragged data.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <param name="effect">The effect that was applied, when the drag ran.</param>
    /// <returns><see langword="true"/> when the operating system ran the drag; <see langword="false"/> when it must run inside the process.</returns>
    internal static bool TryRun(DependencyObject dragSource, IDataObject data, DragDropEffects allowedEffects, out DragDropEffects effect)
    {
        effect = DragDropEffects.None;
        if (NativeDragDropHost.Find(dragSource) is not { } service)
        {
            return false;
        }

        var session = new NativeDragSession(dragSource, service);
        if (!service.TryBegin(data, allowedEffects, session))
        {
            return false;
        }

        if (!session._ended)
        {
            Dispatcher.PushFrame(session._frame);
        }

        effect = session._result;
        return true;
    }

    /// <summary>Ends the drag.</summary>
    /// <param name="effect">The effect the drag returns.</param>
    private void End(DragDropEffects effect)
    {
        if (_ended)
        {
            return;
        }

        _ended = true;
        _result = effect;
        _frame.Continue = false;
    }
}
