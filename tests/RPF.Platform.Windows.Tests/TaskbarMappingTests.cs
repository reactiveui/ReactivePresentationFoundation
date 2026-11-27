// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using System.Windows.Shell;
using RPF.Platform.Windows.Shell;

namespace RPF.Platform.Windows.Tests;

/// <summary>Verifies the values that the taskbar item of a window maps to for <c>ITaskbarList3</c>, which need no Windows to compute.</summary>
public sealed class TaskbarMappingTests
{
    /// <summary>The size of <c>THUMBBUTTON</c> on a 64-bit process: three integers, padding, an icon handle, 260 characters and the flags, padded to 8.</summary>
    private const int ThumbButtonSize64 = 552;

    /// <summary>The size of <c>THUMBBUTTON</c> on a 32-bit process.</summary>
    private const int ThumbButtonSize32 = 540;

    /// <summary>The size of a pointer on a 64-bit process.</summary>
    private const int Pointer64 = 8;

    /// <summary>The scale of a display at 150 percent.</summary>
    private const double Scale = 1.5;

    /// <summary>The icon handle that the checks hand out.</summary>
    private const int IconHandle = 77;

    /// <summary>The index of the last button.</summary>
    private const int LastButton = 6;

    /// <summary>The index of the second button.</summary>
    private const int SecondButton = 1;

    /// <summary>The index of the third button.</summary>
    private const int ThirdButton = 2;

    /// <summary>Half of the progress.</summary>
    private const double Half = 0.5;

    /// <summary>Half of the progress in thousandths.</summary>
    private const ulong HalfCompleted = 500;

    /// <summary>The left of the clip.</summary>
    private const double ClipLeft = 10;

    /// <summary>The top of the clip.</summary>
    private const double ClipTop = 20;

    /// <summary>The width of the clip.</summary>
    private const double ClipWidth = 100;

    /// <summary>The height of the clip.</summary>
    private const double ClipHeight = 200;

    /// <summary>The left of the clip at 150 percent, in pixels.</summary>
    private const int PixelLeft = 15;

    /// <summary>The top of the clip at 150 percent, in pixels.</summary>
    private const int PixelTop = 30;

    /// <summary>The right of the clip at 150 percent, in pixels.</summary>
    private const int PixelRight = 165;

    /// <summary>The bottom of the clip at 150 percent, in pixels.</summary>
    private const int PixelBottom = 330;

    /// <summary>The structure that the taskbar reads has the size that the native header gives it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbButtonHasTheNativeSize()
    {
        await Assert.That(ThumbButtonBuffer.Size).IsEqualTo(IntPtr.Size == Pointer64 ? ThumbButtonSize64 : ThumbButtonSize32);
    }

    /// <summary>Each progress state maps to its taskbar flag, and an undefined state to none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressStatesMapToTheirFlags()
    {
        await Assert.That(TaskbarMapping.ProgressFlag(TaskbarItemProgressState.None)).IsEqualTo(TaskbarMapping.ProgressNone);
        await Assert.That(TaskbarMapping.ProgressFlag(TaskbarItemProgressState.Indeterminate)).IsEqualTo(TaskbarMapping.ProgressIndeterminate);
        await Assert.That(TaskbarMapping.ProgressFlag(TaskbarItemProgressState.Normal)).IsEqualTo(TaskbarMapping.ProgressNormal);
        await Assert.That(TaskbarMapping.ProgressFlag(TaskbarItemProgressState.Error)).IsEqualTo(TaskbarMapping.ProgressError);
        await Assert.That(TaskbarMapping.ProgressFlag(TaskbarItemProgressState.Paused)).IsEqualTo(TaskbarMapping.ProgressPaused);
        await Assert.That(TaskbarMapping.ProgressFlag((TaskbarItemProgressState)byte.MaxValue)).IsEqualTo(TaskbarMapping.ProgressNone);
    }

    /// <summary>The progress value is only set for the states that show one, in thousandths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressValueIsInThousandths()
    {
        await Assert.That(TaskbarMapping.ShowsValue(TaskbarItemProgressState.None)).IsFalse();
        await Assert.That(TaskbarMapping.ShowsValue(TaskbarItemProgressState.Indeterminate)).IsFalse();
        await Assert.That(TaskbarMapping.ShowsValue(TaskbarItemProgressState.Normal)).IsTrue();
        await Assert.That(TaskbarMapping.ShowsValue(TaskbarItemProgressState.Error)).IsTrue();
        await Assert.That(TaskbarMapping.ShowsValue(TaskbarItemProgressState.Paused)).IsTrue();
        await Assert.That(TaskbarMapping.ProgressCompleted(Half)).IsEqualTo(HalfCompleted);
        await Assert.That(TaskbarMapping.ProgressCompleted(1)).IsEqualTo(TaskbarMapping.ProgressTotal);
        await Assert.That(TaskbarMapping.ProgressCompleted(-1)).IsEqualTo(0UL);
    }

    /// <summary>The thumbnail clip is scaled to pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipIsScaledToPixels()
    {
        var pixels = TaskbarMapping.ClipRectangle(new(ClipLeft, ClipTop, ClipWidth, ClipHeight), Scale);
        await Assert.That(pixels.Left).IsEqualTo(PixelLeft);
        await Assert.That(pixels.Top).IsEqualTo(PixelTop);
        await Assert.That(pixels.Right).IsEqualTo(PixelRight);
        await Assert.That(pixels.Bottom).IsEqualTo(PixelBottom);
    }

    /// <summary>The registration adds the most buttons that can be used, all hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationAddsHiddenButtons()
    {
        var buttons = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        TaskbarMapping.FillRegistration(buttons);
        await Assert.That(buttons.Count).IsEqualTo(TaskbarMapping.MaximumThumbButtons);
        await Assert.That(buttons.IdOf(LastButton)).IsEqualTo((uint)LastButton);
        await Assert.That(buttons.FlagsOf(0)).IsEqualTo(TaskbarMapping.ButtonNoBackground | TaskbarMapping.ButtonDisabled | TaskbarMapping.ButtonHidden | TaskbarMapping.ButtonNonInteractive);
        await Assert.That(buttons.MaskOf(0)).IsEqualTo(TaskbarMapping.MaskFlags | TaskbarMapping.MaskIcon | TaskbarMapping.MaskTooltip);
    }

    /// <summary>A visible button maps its state, tooltip and icon; unused buttons are hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleButtonMapsItsState()
    {
        var image = new DrawingImage();
        var asked = new List<ImageSource>();
        var infos = new List<ThumbButtonInfo>
        {
            new() { Description = "Play", ImageSource = image, IsBackgroundVisible = false, IsInteractive = false, DismissWhenClicked = true },
            new() { IsEnabled = false },
        };
        var buttons = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        TaskbarMapping.FillUpdate(
            infos,
            source =>
            {
                asked.Add(source);
                return IconHandle;
            },
            buttons);

        await Assert.That(asked.Count).IsEqualTo(1);
        await Assert.That(buttons.IconOf(0)).IsEqualTo((nint)IconHandle);
        await Assert.That(buttons.TooltipOf(0)).IsEqualTo("Play");
        await Assert.That(buttons.FlagsOf(0)).IsEqualTo(TaskbarMapping.ButtonNoBackground | TaskbarMapping.ButtonNonInteractive | TaskbarMapping.ButtonDismissOnClick);
        await Assert.That(buttons.FlagsOf(SecondButton)).IsEqualTo(TaskbarMapping.ButtonDisabled);
        await Assert.That(buttons.FlagsOf(ThirdButton)).IsEqualTo(TaskbarMapping.ButtonNoBackground | TaskbarMapping.ButtonDisabled | TaskbarMapping.ButtonHidden);
        await Assert.That(buttons.IdOf(ThirdButton)).IsEqualTo((uint)ThirdButton);
    }

    /// <summary>A collapsed button is hidden from the layout, and a hidden button keeps its place without an icon or a background.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapsedAndHiddenButtonsAreMappedAsWpfDoes()
    {
        var infos = new List<ThumbButtonInfo>
        {
            new() { Visibility = Visibility.Collapsed, Description = "gone" },
            new() { Visibility = Visibility.Hidden, Description = "kept", ImageSource = new DrawingImage() },
        };
        var buttons = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        TaskbarMapping.FillUpdate(infos, static _ => IconHandle, buttons);

        await Assert.That(buttons.FlagsOf(0)).IsEqualTo(TaskbarMapping.ButtonHidden);
        await Assert.That(buttons.FlagsOf(SecondButton)).IsEqualTo(TaskbarMapping.ButtonDisabled | TaskbarMapping.ButtonNoBackground);
        await Assert.That(buttons.IconOf(SecondButton)).IsEqualTo((nint)0);
        await Assert.That(buttons.TooltipOf(SecondButton)).IsEqualTo(string.Empty);
    }

    /// <summary>Buttons beyond the seventh are ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonsBeyondTheSeventhAreIgnored()
    {
        var infos = new List<ThumbButtonInfo>();
        for (var i = 0; i < TaskbarMapping.MaximumThumbButtons + ThirdButton; i++)
        {
            infos.Add(new() { Description = i.ToString(CultureInfo.InvariantCulture) });
        }

        var buttons = new ThumbButtonBuffer(TaskbarMapping.MaximumThumbButtons);
        TaskbarMapping.FillUpdate(infos, static _ => 0, buttons);
        await Assert.That(buttons.TooltipOf(LastButton)).IsEqualTo(LastButton.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>A tooltip longer than the field is cut off so that its terminating character fits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LongTooltipIsCutOff()
    {
        var buttons = new ThumbButtonBuffer(1);
        buttons.SetTooltip(0, new('x', ThumbButtonBuffer.TooltipLength + ThirdButton));
        await Assert.That(buttons.TooltipOf(0).Length).IsEqualTo(ThumbButtonBuffer.TooltipLength - 1);
    }
}
