// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Records what the window applies to a taskbar session, so that tests can compare it with what WPF applies.</summary>
internal sealed class FakeTaskbarSession : ITaskbarItemSession
{
    /// <inheritdoc/>
    public event EventHandler? ReapplyRequested;

    /// <inheritdoc/>
    public event EventHandler<int>? ThumbButtonClicked;

    /// <summary>Gets the names of the calls in the order they were made.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the last progress state.</summary>
    internal TaskbarItemProgressState ProgressState { get; private set; }

    /// <summary>Gets the last progress value.</summary>
    internal double ProgressValue { get; private set; }

    /// <summary>Gets the last overlay.</summary>
    internal ImageSource? Overlay { get; private set; }

    /// <summary>Gets the last description.</summary>
    internal string? Description { get; private set; }

    /// <summary>Gets the last clip.</summary>
    internal Rect? Clip { get; private set; }

    /// <summary>Gets the last thumbnail buttons.</summary>
    internal List<ThumbButtonInfo> Buttons { get; } = [];

    /// <summary>Gets whether the session was disposed.</summary>
    internal bool Disposed { get; private set; }

    /// <inheritdoc/>
    public void SetProgress(TaskbarItemProgressState state, double value)
    {
        Calls.Add(nameof(SetProgress));
        ProgressState = state;
        ProgressValue = value;
    }

    /// <inheritdoc/>
    public void SetOverlay(ImageSource? overlay)
    {
        Calls.Add(nameof(SetOverlay));
        Overlay = overlay;
    }

    /// <inheritdoc/>
    public void SetDescription(string description)
    {
        Calls.Add(nameof(SetDescription));
        Description = description;
    }

    /// <inheritdoc/>
    public void SetThumbnailClip(Rect? clip)
    {
        Calls.Add(nameof(SetThumbnailClip));
        Clip = clip;
    }

    /// <inheritdoc/>
    public void SetThumbButtons(IReadOnlyList<ThumbButtonInfo> buttons)
    {
        Calls.Add(nameof(SetThumbButtons));
        Buttons.Clear();
        Buttons.AddRange(buttons);
    }

    /// <inheritdoc/>
    public void Dispose() => Disposed = true;

    /// <summary>Acts as the platform telling the window that the user clicked a button.</summary>
    /// <param name="index">The index of the button.</param>
    internal void Click(int index) => ThumbButtonClicked?.Invoke(this, index);

    /// <summary>Acts as the platform asking for everything to be applied again.</summary>
    internal void RequestReapply() => ReapplyRequested?.Invoke(this, EventArgs.Empty);
}
