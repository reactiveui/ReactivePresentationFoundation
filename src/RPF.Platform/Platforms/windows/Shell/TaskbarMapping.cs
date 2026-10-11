// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (UpdateTaskbar* methods).
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Shell;

/// <summary>Maps the taskbar item of a window to the values <c>ITaskbarList3</c> takes. Everything here is free of calls into the system.</summary>
internal static class TaskbarMapping
{
    /// <summary>The number of thumbnail buttons that a window can have, which the taskbar fixes when the buttons are first added.</summary>
    internal const int MaximumThumbButtons = 7;

    /// <summary>The <c>TBPF_NOPROGRESS</c> value: no progress bar.</summary>
    internal const uint ProgressNone = 0;

    /// <summary>The <c>TBPF_INDETERMINATE</c> value: a bar that shows no value.</summary>
    internal const uint ProgressIndeterminate = 0x1;

    /// <summary>The <c>TBPF_NORMAL</c> value: a green bar.</summary>
    internal const uint ProgressNormal = 0x2;

    /// <summary>The <c>TBPF_ERROR</c> value: a red bar.</summary>
    internal const uint ProgressError = 0x4;

    /// <summary>The <c>TBPF_PAUSED</c> value: a yellow bar.</summary>
    internal const uint ProgressPaused = 0x8;

    /// <summary>The <c>THBF_ENABLED</c> value.</summary>
    internal const uint ButtonEnabled = 0x0;

    /// <summary>The <c>THBF_DISABLED</c> value.</summary>
    internal const uint ButtonDisabled = 0x1;

    /// <summary>The <c>THBF_DISMISSONCLICK</c> value.</summary>
    internal const uint ButtonDismissOnClick = 0x2;

    /// <summary>The <c>THBF_NOBACKGROUND</c> value.</summary>
    internal const uint ButtonNoBackground = 0x4;

    /// <summary>The <c>THBF_HIDDEN</c> value.</summary>
    internal const uint ButtonHidden = 0x8;

    /// <summary>The <c>THBF_NONINTERACTIVE</c> value.</summary>
    internal const uint ButtonNonInteractive = 0x10;

    /// <summary>The <c>THB_ICON</c> value.</summary>
    internal const uint MaskIcon = 0x2;

    /// <summary>The <c>THB_TOOLTIP</c> value.</summary>
    internal const uint MaskTooltip = 0x4;

    /// <summary>The <c>THB_FLAGS</c> value.</summary>
    internal const uint MaskFlags = 0x8;

    /// <summary>The <c>THBN_CLICKED</c> notification, which arrives in the high word of the parameter of <c>WM_COMMAND</c>.</summary>
    internal const int ButtonClicked = 0x1800;

    /// <summary>The precision of the progress value: the bar is divided into this many parts, which is the total that the completed part is relative to.</summary>
    internal const ulong ProgressTotal = 1000;

    /// <summary>The fields that every button sets.</summary>
    private const uint AllFields = MaskFlags | MaskIcon | MaskTooltip;

    /// <summary>Maps a progress state to the flag of the taskbar.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The <c>TBPF_*</c> flag.</returns>
    internal static uint ProgressFlag(TaskbarItemProgressState state) => state switch
    {
        TaskbarItemProgressState.Error => ProgressError,
        TaskbarItemProgressState.Indeterminate => ProgressIndeterminate,
        TaskbarItemProgressState.Normal => ProgressNormal,
        TaskbarItemProgressState.Paused => ProgressPaused,
        _ => ProgressNone,
    };

    /// <summary>Tells whether a progress state shows a value.</summary>
    /// <param name="state">The state.</param>
    /// <returns>False for None and Indeterminate, which show none.</returns>
    internal static bool ShowsValue(TaskbarItemProgressState state) => state is not (TaskbarItemProgressState.None or TaskbarItemProgressState.Indeterminate);

    /// <summary>Maps a progress value from 0 to 1 to the completed part of <see cref="ProgressTotal"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The completed part.</returns>
    internal static ulong ProgressCompleted(double value) => (ulong)(Math.Clamp(value, 0D, 1D) * ProgressTotal);

    /// <summary>Maps a clip in device-independent units to pixels.</summary>
    /// <param name="clip">The clip, relative to the client area.</param>
    /// <param name="scale">The pixels per device-independent unit.</param>
    /// <returns>The rectangle in pixels.</returns>
    internal static NativeRect ClipRectangle(Rect clip, double scale) => new()
    {
        Left = (int)(clip.Left * scale),
        Top = (int)(clip.Top * scale),
        Right = (int)(clip.Right * scale),
        Bottom = (int)(clip.Bottom * scale),
    };

    /// <summary>Fills the buttons that <c>ThumbBarAddButtons</c> registers: all of them, hidden, because the taskbar needs to know the most buttons that will ever be used.</summary>
    /// <param name="buttons">Receives the buttons.</param>
    internal static void FillRegistration(ThumbButtonBuffer buttons)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            buttons.Set(i, AllFields, ButtonNoBackground | ButtonDisabled | ButtonHidden | ButtonNonInteractive);
        }
    }

    /// <summary>Fills the buttons that <c>ThumbBarUpdateButtons</c> sets from the buttons of a taskbar item; the rest are hidden.</summary>
    /// <param name="infos">The buttons of the taskbar item, in order. Buttons beyond the seventh are ignored.</param>
    /// <param name="icon">Creates the icon of an image, or returns 0 for none.</param>
    /// <param name="buttons">Receives the buttons.</param>
    internal static void FillUpdate(IReadOnlyList<ThumbButtonInfo> infos, Func<ImageSource, nint> icon, ThumbButtonBuffer buttons)
    {
        var used = Math.Min(infos.Count, buttons.Count);
        for (var i = 0; i < used; i++)
        {
            FillButton(infos[i], i, icon, buttons);
        }

        for (var i = used; i < buttons.Count; i++)
        {
            buttons.Set(i, AllFields, ButtonNoBackground | ButtonDisabled | ButtonHidden);
        }
    }

    /// <summary>Fills one button.</summary>
    /// <param name="info">The button of the taskbar item.</param>
    /// <param name="index">The index of the button.</param>
    /// <param name="icon">Creates the icon of an image.</param>
    /// <param name="buttons">Receives the button.</param>
    private static void FillButton(ThumbButtonInfo info, int index, Func<ImageSource, nint> icon, ThumbButtonBuffer buttons)
    {
        // Hidden removes the button from the layout of the buttons.
        if (info.Visibility == Visibility.Collapsed)
        {
            buttons.Set(index, AllFields, ButtonHidden);
            return;
        }

        // WPF's hidden keeps the place: the button is disabled, has no background and has no icon.
        if (info.Visibility == Visibility.Hidden)
        {
            buttons.Set(index, AllFields, ButtonDisabled | ButtonNoBackground);
            return;
        }

        buttons.Set(index, AllFields, FlagsOf(info));
        buttons.SetTooltip(index, info.Description ?? string.Empty);
        if (info.ImageSource is null)
        {
            return;
        }

        buttons.SetIcon(index, icon(info.ImageSource));
    }

    /// <summary>Builds the flags of a visible button.</summary>
    /// <param name="info">The button.</param>
    /// <returns>The <c>THBF_*</c> flags.</returns>
    private static uint FlagsOf(ThumbButtonInfo info)
    {
        var flags = info.IsEnabled ? ButtonEnabled : ButtonDisabled;
        if (!info.IsBackgroundVisible)
        {
            flags |= ButtonNoBackground;
        }

        // Interactivity is separate from being enabled.
        if (!info.IsInteractive)
        {
            flags |= ButtonNonInteractive;
        }

        if (info.DismissWhenClicked)
        {
            flags |= ButtonDismissOnClick;
        }

        return flags;
    }
}
