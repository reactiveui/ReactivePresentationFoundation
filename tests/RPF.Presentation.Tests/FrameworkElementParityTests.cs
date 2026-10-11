// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Tests the FrameworkElement, FrameworkContentElement and Binding members added for WPF parity.</summary>
public class FrameworkElementParityTests
{
    /// <summary>Verifies the cursor properties round-trip on both element kinds.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ForceCursorRoundTrips()
    {
        FrameworkElement element = new();
        FrameworkContentElement content = new();

        element.ForceCursor = true;
        content.ForceCursor = true;

        await Assert.That(element.ForceCursor).IsTrue();
        await Assert.That(content.ForceCursor).IsTrue();
        await Assert.That(element.Cursor).IsNull();
    }

    /// <summary>Verifies the element Triggers collection accepts only event triggers.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TriggersRejectNonEventTriggers()
    {
        FrameworkElement element = new();
        await Assert.That(element.ShouldSerializeTriggers()).IsFalse();

        element.Triggers.Add(new EventTrigger(FrameworkElement.LoadedEvent));

        await Assert.That(element.ShouldSerializeTriggers()).IsTrue();
        await Assert.That(() => element.Triggers.Add(new Trigger())).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies BeginStoryboard rejects a null storyboard.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BeginStoryboardRejectsNull()
    {
        FrameworkElement element = new();
        FrameworkContentElement content = new();

        await Assert.That(() => element.BeginStoryboard(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => content.BeginStoryboard(null!, HandoffBehavior.Compose)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies TargetUpdated is raised for a binding that opts in.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TargetUpdatedIsRaisedWhenRequested()
    {
        TextBlock block = new() { DataContext = "value" };
        var raised = 0;
        block.TargetUpdated += (_, _) => raised++;

        _ = block.SetBinding(TextBlock.TextProperty, new Binding { NotifyOnTargetUpdated = true });

        await Assert.That(raised).IsGreaterThan(0);
        await Assert.That(block.Text).IsEqualTo("value");
    }

    /// <summary>Verifies the new Binding properties round-trip.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BindingNotificationPropertiesRoundTrip()
    {
        Binding binding = new("Name") { NotifyOnSourceUpdated = true, IsAsync = true, XPath = "a/b" };

        await Assert.That(binding.NotifyOnSourceUpdated).IsTrue();
        await Assert.That(binding.IsAsync).IsTrue();
        await Assert.That(binding.XPath).IsEqualTo("a/b");
        await Assert.That(binding.ShouldSerializePath()).IsTrue();
    }
}
