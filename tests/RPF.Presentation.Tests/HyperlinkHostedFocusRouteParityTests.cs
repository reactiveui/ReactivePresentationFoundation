// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted logical focus routes against native WPF observations.</summary>
public sealed class HyperlinkHostedFocusRouteParityTests
{
    /// <summary>Both logical focus events bubble from document content through the editor.</summary>
    /// <param name="gotFocus">Whether to raise GotFocus instead of LostFocus.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task LogicalFocusBubblesThroughRichTextBox(bool gotFocus)
    {
        var (route, sourcesMatch) = await RunOnSta(() =>
        {
            var link = new Hyperlink(new Run("link"));
            var paragraph = new Paragraph(link);
            var document = new FlowDocument(paragraph);
            var editor = new RichTextBox(document);
            var border = new Border { Child = editor };
            var routedEvent = gotFocus ? FocusManager.GotFocusEvent : FocusManager.LostFocusEvent;
            var calls = new List<string>();
            var observedSourcesMatch = true;
            RoutedEventHandler handler = (sender, args) =>
            {
                calls.Add(sender.GetType().Name);
                observedSourcesMatch &= ReferenceEquals(args.Source, link) && ReferenceEquals(args.OriginalSource, link);
            };

            link.AddHandler(routedEvent, handler);
            paragraph.AddHandler(routedEvent, handler);
            document.AddHandler(routedEvent, handler);
            editor.AddHandler(routedEvent, handler);
            border.AddHandler(routedEvent, handler);
            link.RaiseEvent(new(routedEvent));
            return (string.Join(",", calls), observedSourcesMatch);
        });

        await Assert.That(route).IsEqualTo("Hyperlink,Paragraph,FlowDocument,RichTextBox,Border");
        await Assert.That(sourcesMatch).IsTrue();
    }

    /// <summary>Executes the complete input-element scenario on one STA thread on Windows.</summary>
    /// <typeparam name="T">The value returned by the scenario.</typeparam>
    /// <param name="scenario">The work to execute.</param>
    /// <returns>The scenario result.</returns>
    private static Task<T> RunOnSta<T>(Func<T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(scenario());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
