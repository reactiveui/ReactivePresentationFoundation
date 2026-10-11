// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks navigation route continuation through text hosts.</summary>
public sealed class HyperlinkHostedRouteParityTests
{
    /// <summary>Navigation from inline content reaches its text block and visual ancestor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NavigationBubblesThroughTextBlock()
    {
        var (route, sourcePreserved) = await RunOnSta(() =>
        {
            var link = new Hyperlink(new Run("link"));
            var textBlock = new TextBlock();
            textBlock.Inlines.Add(link);
            var border = new Border { Child = textBlock };
            var calls = new List<string>();
            var sourcesMatch = true;
            RequestNavigateEventHandler handler = (sender, args) =>
            {
                calls.Add(sender.GetType().Name);
                sourcesMatch &= ReferenceEquals(args.Source, link) && ReferenceEquals(args.OriginalSource, link);
            };
            link.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            textBlock.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            border.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            link.RaiseEvent(new RequestNavigateEventArgs(new Uri("https://example.test/"), string.Empty));
            return (string.Join(",", calls), sourcesMatch);
        });
        await Assert.That(route).IsEqualTo("Hyperlink,TextBlock,Border");
        await Assert.That(sourcePreserved).IsTrue();
    }

    /// <summary>Navigation from a document reaches its editor and visual ancestor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NavigationBubblesThroughRichTextBox()
    {
        var (route, sourcePreserved) = await RunOnSta(() =>
        {
            var link = new Hyperlink(new Run("link"));
            var paragraph = new Paragraph(link);
            var document = new FlowDocument(paragraph);
            var editor = new RichTextBox(document);
            var border = new Border { Child = editor };
            var calls = new List<string>();
            var sourcesMatch = true;
            RequestNavigateEventHandler handler = (sender, args) =>
            {
                calls.Add(sender.GetType().Name);
                sourcesMatch &= ReferenceEquals(args.Source, link) && ReferenceEquals(args.OriginalSource, link);
            };
            link.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            paragraph.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            document.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            editor.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            border.AddHandler(Hyperlink.RequestNavigateEvent, handler);
            link.RaiseEvent(new RequestNavigateEventArgs(new Uri("https://example.test/"), string.Empty));
            return (string.Join(",", calls), sourcesMatch);
        });
        await Assert.That(route).IsEqualTo("Hyperlink,Paragraph,FlowDocument,RichTextBox,Border");
        await Assert.That(sourcePreserved).IsTrue();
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
