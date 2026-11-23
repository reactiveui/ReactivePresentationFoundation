// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Reads the synchronized input pattern, the active text position event and the geometry of a password box through the in-process UI Automation client.</summary>
[NotInParallel]
public sealed class SynchronizedInputAndTextGeometryTests
{
    /// <summary>The font size in pixels.</summary>
    private const double FontPixels = 12;

    /// <summary>The password of the password box.</summary>
    private const string Secret = "secret";

    /// <summary>The element that handles the input reaches the target, and an input of another type is discarded.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReportsWhereSynchronizedInputEndsUp()
    {
        var result = await UiaScene.Run(static () =>
        {
            var button = new Button { Content = "go" };
            button.KeyUp += static (_, e) => e.Handled = true;
            using UiaContentScene scene = new(button);
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var element = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Button));
            var pattern = (SynchronizedInputPattern)element.GetCurrentPattern(SynchronizedInputPattern.Pattern);
            List<string> received = [];
            AutomationEventHandler handler = (_, e) => received.Add(e.EventId.ProgrammaticName);
            Automation.AddAutomationEventHandler(SynchronizedInputPattern.InputReachedTargetEvent, element, TreeScope.Element, handler);
            Automation.AddAutomationEventHandler(SynchronizedInputPattern.InputDiscardedEvent, element, TreeScope.Element, handler);
            try
            {
                pattern.StartListening(SynchronizedInputType.KeyUp);
                _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.A) { RoutedEvent = Keyboard.KeyUpEvent, Source = button });
                UiaScene.Pump();
                pattern.StartListening(SynchronizedInputType.KeyUp);
                _ = InputManager.Current.ProcessInput(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent, Source = button });
                UiaScene.Pump();
                return string.Join('|', received);
            }
            finally
            {
                Automation.RemoveAllEventHandlers();
            }
        });

        await Assert.That(result).IsEqualTo("SynchronizedInputPatternIdentifiers.InputReachedTargetEvent|SynchronizedInputPatternIdentifiers.InputDiscardedEvent");
    }

    /// <summary>A text peer that raises the active text position changed event hands the client the range.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HandsTheClientTheRangeOfTheActiveTextPosition()
    {
        var result = await UiaScene.Run(static () =>
        {
            var box = new RichTextBox(new FlowDocument(new Paragraph(new Run("Hello world"))));
            using UiaContentScene scene = new(box);
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var element = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Document));
            List<string> received = [];
            AutomationEventHandler handler = (_, e) => received.Add($"{e.EventId.ProgrammaticName}:{e.GetType().Name}");
            Automation.AddAutomationEventHandler(AutomationElement.ActiveTextPositionChangedEvent, element, TreeScope.Element, handler);
            try
            {
                var peer = (TextAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(box)!;
                _ = peer.GetPattern(PatternInterface.Text);
                peer.RaiseActiveTextPositionChangedEvent(box.Document.ContentStart, box.Document.ContentEnd);
                UiaScene.Pump();
                return string.Join('|', received);
            }
            finally
            {
                Automation.RemoveAllEventHandlers();
            }
        });

        await Assert.That(result).IsEqualTo("AutomationElementIdentifiers.ActiveTextPositionChangedEvent:ActiveTextPositionChangedEventArgs");
    }

    /// <summary>The characters of a password box have rectangles, and the text of the range is only the mask.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsTheMaskOfAPasswordBox()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaContentScene scene = new(new PasswordBox { Password = Secret, FontSize = FontPixels, VerticalAlignment = VerticalAlignment.Top });
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var edit = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Edit));
            var pattern = (TextPattern)edit.GetCurrentPattern(TextPattern.Pattern);
            var rectangles = pattern.DocumentRange.GetBoundingRectangles();
            return UiaFind.Join(rectangles.Length, rectangles[0].Width > 0, pattern.DocumentRange.GetText(-1).Contains(Secret, StringComparison.Ordinal), pattern.GetVisibleRanges().Length);
        });

        await Assert.That(result).IsEqualTo("1|True|False|1");
    }
}
