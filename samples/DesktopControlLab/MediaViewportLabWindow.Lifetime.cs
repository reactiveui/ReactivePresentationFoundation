// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace DesktopControlLab;

/// <summary>Completes owned sample cleanup even when actual public media change callbacks throw.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>Fences nested public commands while a media owner is crossing synchronous callbacks.</summary>
    private bool _mediaCommandActive;

    /// <summary>Admits one owner-thread media command while cleanup remains independently callable.</summary>
    /// <param name="allowClosed">Whether this is an idempotent public close.</param>
    private void BeginMediaCommand(bool allowClosed = false)
    {
        VerifyAccess();
        if (!allowClosed)
        {
            VerifySessionOpen();
        }

        if (_mediaCommandActive)
        {
            throw new InvalidOperationException("A media command is already running; reentrant media commands are not supported.");
        }

        _mediaCommandActive = true;
    }

    /// <summary>Closes both genuine media owners and clears their source/status state after all attempts.</summary>
    private void RetireMedia()
    {
        ExceptionDispatchInfo? failure = null;
        AttemptCleanup(() => _element.LoadedBehavior = System.Windows.Controls.MediaState.Manual, ref failure);
        AttemptCleanup(() => _element.UnloadedBehavior = System.Windows.Controls.MediaState.Close, ref failure);
        AttemptCleanup(_element.Close, ref failure);
        AttemptCleanup(() => _element.Source = null, ref failure);
        AttemptCleanup(_player.Close, ref failure);
        _elementOpened = false;
        _playerOpened = false;
        _elementEvent = "closed";
        _playerEvent = "closed";
        AttemptCleanup(_playerSurface.InvalidateVisual, ref failure);
        _mediaEvent = "Both media sessions closed";
        failure?.Throw();
    }

    /// <summary>Attempts every actual owned release and preserves the first callback error.</summary>
    private void RetireSession()
    {
        ExceptionDispatchInfo? failure = null;
        AttemptCleanup(StopScenario, ref failure);
        _sampleTimer.Stop();
        _sampleTimer.Tick -= Sample;
        _runTimer.Tick -= AdvanceScenario;
        AttemptCleanup(() => SetAnimation(false), ref failure);
        ReadBackendObservation = null;
        _element.MediaOpened -= ElementOpened;
        _element.MediaEnded -= ElementEnded;
        _element.MediaFailed -= ElementFailed;
        _player.MediaOpened -= PlayerOpened;
        _player.MediaEnded -= PlayerEnded;
        _player.MediaFailed -= PlayerFailed;
        AttemptCleanup(RetireMedia, ref failure);
        AttemptCleanup(_playerSurface.Detach, ref failure);
        AttemptCleanup(_viewport.Children.Clear, ref failure);
        AttemptCleanup(() => _viewport.Camera = null, ref failure);
        _sharedMesh = null;
        _sharedMaterial = null;
        _process.Dispose();
        Closed -= SessionClosed;
        failure?.Throw();
    }

    /// <summary>Independently attempts a real release rather than masking an earlier failure with a later one.</summary>
    private static void AttemptCleanup(Action operation, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            operation();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Rejects new owned work after close has started, including reentrant public media change callbacks.</summary>
    private void VerifySessionOpen()
    {
        VerifyAccess();
        if (Volatile.Read(ref _closed) != 0)
        {
            throw new InvalidOperationException("The media and three-dimensional lab session is closed.");
        }
    }
}
