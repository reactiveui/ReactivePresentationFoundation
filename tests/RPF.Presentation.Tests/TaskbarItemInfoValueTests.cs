// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the defaults and the coercion of the values of <see cref="TaskbarItemInfo"/> and <see cref="ThumbButtonInfo"/>, as WPF has them.</summary>
[NotInParallel]
public sealed class TaskbarItemInfoValueTests
{
    /// <summary>The length that a native button description is limited to, including its terminating character.</summary>
    private const int NativeDescriptionLength = 260;

    /// <summary>A progress value above the range.</summary>
    private const double AboveRange = 7;

    /// <summary>A progress value below the range.</summary>
    private const double BelowRange = -3;

    /// <summary>A state that is not defined.</summary>
    private const int UndefinedState = 99;

    /// <summary>A margin side.</summary>
    private const double Side = 4;

    /// <summary>The description of a taskbar item is empty until it is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescriptionStartsEmpty()
    {
        await Assert.That(new TaskbarItemInfo().Description).IsEqualTo(string.Empty);
        await Assert.That(new ThumbButtonInfo().Description).IsEqualTo(string.Empty);
    }

    /// <summary>A progress value is limited to the range from 0 to 1, and NaN becomes 0.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressValueIsLimitedToTheRange()
    {
        var info = new TaskbarItemInfo { ProgressValue = AboveRange };
        var above = info.ProgressValue;
        info.ProgressValue = BelowRange;
        var below = info.ProgressValue;
        info.ProgressValue = double.NaN;
        await Assert.That(above).IsEqualTo(1D);
        await Assert.That(below).IsEqualTo(0D);
        await Assert.That(info.ProgressValue).IsEqualTo(0D);
    }

    /// <summary>A progress state that is not defined means no progress.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedProgressStateMeansNoProgress()
    {
        var info = new TaskbarItemInfo { ProgressState = (TaskbarItemProgressState)UndefinedState };
        await Assert.That(info.ProgressState).IsEqualTo(TaskbarItemProgressState.None);
    }

    /// <summary>A thumbnail clip margin with a negative, NaN or infinite side is treated as no margin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidClipMarginMeansNoMargin()
    {
        var info = new TaskbarItemInfo { ThumbnailClipMargin = new(Side, Side, Side, -Side) };
        var negative = info.ThumbnailClipMargin;
        info.ThumbnailClipMargin = new(Side, double.NaN, Side, Side);
        var notANumber = info.ThumbnailClipMargin;
        info.ThumbnailClipMargin = new(Side, Side, double.PositiveInfinity, Side);
        var infinite = info.ThumbnailClipMargin;
        info.ThumbnailClipMargin = new(Side);
        await Assert.That(negative).IsEqualTo(default(Thickness));
        await Assert.That(notANumber).IsEqualTo(default(Thickness));
        await Assert.That(infinite).IsEqualTo(default(Thickness));
        Thickness expected = new(Side);
        await Assert.That(info.ThumbnailClipMargin).IsEqualTo(expected);
    }

    /// <summary>A fresh taskbar item has an empty, changeable set of thumbnail buttons.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonsStartEmptyAndChangeable()
    {
        var info = new TaskbarItemInfo();
        info.ThumbButtonInfos.Add(new());
        await Assert.That(info.ThumbButtonInfos.Count).IsEqualTo(1);
    }

    /// <summary>The background of a thumbnail button is visible by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonBackgroundIsVisibleByDefault()
    {
        await Assert.That(new ThumbButtonInfo().IsBackgroundVisible).IsTrue();
    }

    /// <summary>A description of the length of the native field or more is shortened so that the terminating character fits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LongButtonDescriptionIsShortened()
    {
        var button = new ThumbButtonInfo { Description = new('a', NativeDescriptionLength + 1) };
        var shortened = button.Description;
        button.Description = new('b', NativeDescriptionLength - 1);
        await Assert.That(shortened.Length).IsEqualTo(NativeDescriptionLength - 1);
        await Assert.That(button.Description.Length).IsEqualTo(NativeDescriptionLength - 1);
    }

    /// <summary>A button is disabled while its command cannot run, and enabled again when it can, unless the button was disabled itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonFollowsTheCommandThatCanRun()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var command = new SwitchableCommand { CanRun = false };
            var button = new ThumbButtonInfo { Command = command };
            var disabled = button.IsEnabled;
            command.CanRun = true;
            var enabled = button.IsEnabled;
            button.IsEnabled = false;
            command.CanRun = false;
            command.CanRun = true;
            var stillDisabled = button.IsEnabled;
            button.Command = null!;
            return (disabled, enabled, stillDisabled);
        });

        await Assert.That(result.disabled).IsFalse();
        await Assert.That(result.enabled).IsTrue();
        await Assert.That(result.stillDisabled).IsFalse();
    }
}
