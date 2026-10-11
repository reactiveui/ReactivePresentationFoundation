// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how a message box is mapped onto the buttons, the style and the keys of a Cocoa alert.</summary>
public sealed class MacMessageBoxPlanTests
{
    /// <summary>The value an alert returns for its first button.</summary>
    private const long FirstResponse = MacMessageBoxPlan.FirstButtonResponse;

    /// <summary>The caption of the test message boxes.</summary>
    private const string Caption = "Caption";

    /// <summary>The text of the test message boxes.</summary>
    private const string Message = "Text";

    /// <summary>An answer that names no button of a box with two buttons.</summary>
    private const long BeyondTheButtons = FirstResponse + 2;

    /// <summary>Verifies the buttons read from left to right as on Windows: an alert puts its first button on the right, so they are added in reverse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonsAreAddedInReverseReadingOrder()
    {
        var plan = MacMessageBoxPlan.Create(MessageBoxButton.YesNoCancel, MessageBoxImage.None, MessageBoxResult.None, Caption, Message);

        await Assert.That(plan.Buttons).IsEquivalentTo([MessageBoxResult.Cancel, MessageBoxResult.No, MessageBoxResult.Yes]);
    }

    /// <summary>Verifies the default result answers Return, and a result outside the set selects the first button of the reading order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultResultAnswersReturn()
    {
        var named = MacMessageBoxPlan.Create(MessageBoxButton.YesNoCancel, MessageBoxImage.None, MessageBoxResult.No, Caption, Message);
        var unnamed = MacMessageBoxPlan.Create(MessageBoxButton.YesNoCancel, MessageBoxImage.None, MessageBoxResult.OK, Caption, Message);

        await Assert.That(named.Buttons[named.DefaultIndex]).IsEqualTo(MessageBoxResult.No);
        await Assert.That(named.KeyEquivalentOf(named.DefaultIndex)).IsEqualTo(MacMessageBoxPlan.ReturnKey);
        await Assert.That(unnamed.Buttons[unnamed.DefaultIndex]).IsEqualTo(MessageBoxResult.Yes);
    }

    /// <summary>Verifies Escape answers the button Windows reports for the close box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapeAnswersTheCloseResult()
    {
        var yesNo = MacMessageBoxPlan.Create(MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.Yes, Caption, Message);
        var single = MacMessageBoxPlan.Create(MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.OK, Caption, Message);
        var abortRetryIgnore = MacMessageBoxPlan.Create(MessageBoxButton.AbortRetryIgnore, MessageBoxImage.None, MessageBoxResult.Abort, Caption, Message);

        await Assert.That(yesNo.Buttons[yesNo.EscapeIndex]).IsEqualTo(MessageBoxResult.No);
        await Assert.That(yesNo.KeyEquivalentOf(yesNo.EscapeIndex)).IsEqualTo(MacMessageBoxPlan.EscapeKey);
        await Assert.That(single.CloseResult).IsEqualTo(MessageBoxResult.OK);
        await Assert.That(abortRetryIgnore.Buttons[abortRetryIgnore.EscapeIndex]).IsEqualTo(MessageBoxResult.Ignore);
    }

    /// <summary>Verifies the answer of the alert is mapped to the result of the button, and one that names no button to the close result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResponseMapsToTheResultOfTheButton()
    {
        var plan = MacMessageBoxPlan.Create(MessageBoxButton.OKCancel, MessageBoxImage.None, MessageBoxResult.OK, Caption, Message);

        await Assert.That(plan.ResultOf(FirstResponse)).IsEqualTo(MessageBoxResult.Cancel);
        await Assert.That(plan.ResultOf(FirstResponse + 1)).IsEqualTo(MessageBoxResult.OK);
        await Assert.That(plan.ResultOf(BeyondTheButtons)).IsEqualTo(MessageBoxResult.Cancel);
        await Assert.That(plan.ResultOf(0)).IsEqualTo(MessageBoxResult.Cancel);
    }

    /// <summary>Verifies the icon selects the alert style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IconSelectsTheStyle()
    {
        await Assert.That(StyleOf(MessageBoxImage.Error)).IsEqualTo(MacAlertStyle.Critical);
        await Assert.That(StyleOf(MessageBoxImage.Stop)).IsEqualTo(MacAlertStyle.Critical);
        await Assert.That(StyleOf(MessageBoxImage.Warning)).IsEqualTo(MacAlertStyle.Warning);
        await Assert.That(StyleOf(MessageBoxImage.Information)).IsEqualTo(MacAlertStyle.Informational);
        await Assert.That(StyleOf(MessageBoxImage.Question)).IsEqualTo(MacAlertStyle.Informational);
        await Assert.That(StyleOf(MessageBoxImage.None)).IsEqualTo(MacAlertStyle.Informational);
    }

    /// <summary>Verifies the caption is the bold text and the text the text under it, and that a box without a caption shows its text in bold.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptionAndTextBecomeTheTextsOfTheAlert()
    {
        var captioned = MacMessageBoxPlan.Create(MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.OK, Caption, Message);
        var plain = MacMessageBoxPlan.Create(MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.OK, string.Empty, Message);

        await Assert.That(captioned.MessageText).IsEqualTo(Caption);
        await Assert.That(captioned.InformativeText).IsEqualTo(Message);
        await Assert.That(plain.MessageText).IsEqualTo(Message);
        await Assert.That(plain.InformativeText).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies every button of every set has a title.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryResultHasATitle()
    {
        await Assert.That(MacMessageBoxPlan.TitleOf(MessageBoxResult.TryAgain)).IsEqualTo("Try Again");
        await Assert.That(MacMessageBoxPlan.TitleOf(MessageBoxResult.Continue)).IsEqualTo("Continue");
        await Assert.That(MacMessageBoxPlan.TitleOf(MessageBoxResult.Yes)).IsEqualTo("Yes");
        await Assert.That(MacMessageBoxPlan.TitleOf(MessageBoxResult.OK)).IsEqualTo("OK");
    }

    /// <summary>Verifies right alignment aligns the texts to the right edge and reading order stays the one of the alert.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAlignAlignsTheTexts()
    {
        var plan = Plan(MessageBoxOptions.RightAlign);

        await Assert.That(plan.TextAlignment).IsEqualTo(MacAlertTextAlignment.Right);
        await Assert.That(plan.IsRightToLeft).IsFalse();
    }

    /// <summary>Verifies right-to-left reading writes the texts from right to left and leaves their alignment to the writing direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RtlReadingWritesTheTextsFromRightToLeft()
    {
        var plan = Plan(MessageBoxOptions.RtlReading);

        await Assert.That(plan.IsRightToLeft).IsTrue();
        await Assert.That(plan.TextAlignment).IsEqualTo(MacAlertTextAlignment.Natural);
    }

    /// <summary>Verifies the options combine, and that the desktop options and no options change nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesktopOptionsAreNoOps()
    {
        var both = Plan(MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
        var desktop = Plan(MessageBoxOptions.DefaultDesktopOnly | MessageBoxOptions.ServiceNotification);
        var none = Plan(MessageBoxOptions.None);

        await Assert.That(both.TextAlignment).IsEqualTo(MacAlertTextAlignment.Right);
        await Assert.That(both.IsRightToLeft).IsTrue();
        await Assert.That(desktop.TextAlignment).IsEqualTo(MacAlertTextAlignment.Natural);
        await Assert.That(desktop.IsRightToLeft).IsFalse();
        await Assert.That(desktop.Buttons).IsEquivalentTo(none.Buttons);
        await Assert.That(desktop.MessageText).IsEqualTo(none.MessageText);
    }

    /// <summary>Plans the alert of a box with an OK button and options.</summary>
    /// <param name="options">The options.</param>
    /// <returns>The plan.</returns>
    private static MacMessageBoxPlan Plan(MessageBoxOptions options) =>
        MacMessageBoxPlan.Create(MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.OK, Caption, Message, options);

    /// <summary>Gets the alert style of an icon.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>The style.</returns>
    private static MacAlertStyle StyleOf(MessageBoxImage icon) => MacMessageBoxPlan.Create(MessageBoxButton.OK, icon, MessageBoxResult.OK, Caption, Message).Style;
}
