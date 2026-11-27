// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that <see cref="VisualDiagnostics.VisualTreeChanged"/> reports added and removed visual children with the arguments of WPF.</summary>
[NotInParallel]
public sealed class VisualTreeChangedEventTests
{
    /// <summary>The number of events of the add and remove scenario.</summary>
    private const int Three = 3;

    /// <summary>The index of the third event.</summary>
    private const int Two = 2;

    /// <summary>An added child is reported with its parent and its index, and a removed child with the index -1.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddAndRemoveAreReported()
    {
        var panel = new StackPanel();
        var first = new Border();
        var second = new Border();
        var events = new List<VisualTreeChangeEventArgs>();
        EventHandler<VisualTreeChangeEventArgs> handler = (_, args) => events.Add(args);
        VisualDiagnostics.VisualTreeChanged += handler;
        VisualDiagnostics.EnableVisualTreeChanged();
        try
        {
            _ = panel.Children.Add(first);
            _ = panel.Children.Add(second);
            panel.Children.Remove(first);
        }
        finally
        {
            VisualDiagnostics.DisableVisualTreeChanged();
            VisualDiagnostics.VisualTreeChanged -= handler;
        }

        await Assert.That(events.Count).IsEqualTo(Three);
        await Assert.That((events[0].ChangeType, events[0].ChildIndex)).IsEqualTo((VisualTreeChangeType.Add, 0));
        await Assert.That((events[1].ChangeType, events[1].ChildIndex)).IsEqualTo((VisualTreeChangeType.Add, 1));
        await Assert.That((events[Two].ChangeType, events[Two].ChildIndex)).IsEqualTo((VisualTreeChangeType.Remove, -1));
        await Assert.That(events[0].Parent).IsSameReferenceAs(panel);
        await Assert.That(events[0].Child).IsSameReferenceAs(first);
        await Assert.That(events[Two].Child).IsSameReferenceAs(first);
    }

    /// <summary>Nothing is reported while the notifications are disabled, even with a subscriber.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NothingIsReportedWhileDisabled()
    {
        var raised = 0;
        EventHandler<VisualTreeChangeEventArgs> handler = (_, _) => raised++;
        VisualDiagnostics.VisualTreeChanged += handler;
        try
        {
            VisualDiagnostics.DisableVisualTreeChanged();
            _ = new StackPanel().Children.Add(new Border());
        }
        finally
        {
            VisualDiagnostics.VisualTreeChanged -= handler;
        }

        await Assert.That(raised).IsEqualTo(0);
    }

    /// <summary>A handler that changes a visual tree while the event is raised gets an error, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChangingTheTreeInTheHandlerIsAnError()
    {
        var panel = new StackPanel();
        var other = new StackPanel();
        EventHandler<VisualTreeChangeEventArgs> handler = (_, _) => other.Children.Add(new Border());
        VisualDiagnostics.VisualTreeChanged += handler;
        VisualDiagnostics.EnableVisualTreeChanged();
        try
        {
            await Assert.That(() => panel.Children.Add(new Border())).Throws<InvalidOperationException>();
        }
        finally
        {
            VisualDiagnostics.DisableVisualTreeChanged();
            VisualDiagnostics.VisualTreeChanged -= handler;
        }
    }
}
#endif
