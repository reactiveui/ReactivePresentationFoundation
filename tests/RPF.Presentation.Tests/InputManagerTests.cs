// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the input manager's devices, menu mode, pipeline ordering and routing.</summary>
[NotInParallel]
public sealed class InputManagerTests
{
    /// <summary>The label recorded for the pre-processing of the processed item.</summary>
    private const string PreProcess = "preProcess";

    /// <summary>The label recorded for the post-processing of the processed item.</summary>
    private const string PostProcess = "postProcess";

    /// <summary>The label recorded for the post-notification of the processed item.</summary>
    private const string PostNotify = "postNotify";

    /// <summary>The number of pre-notifications for an input and the input staged behind it.</summary>
    private const int ExpectedNotifications = 2;

    /// <summary>The key under which the staged-input test marks an item as already staged.</summary>
    private const string StagedKey = "staged";

    /// <summary>The element-local position used to set the mouse target.</summary>
    private static readonly Point TargetPosition = new(1, 1);

    /// <summary>The current input manager is the same instance on repeated access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentIsStableAndExposesPrimaryDevices()
    {
        var manager = InputManager.Current;
        await Assert.That(InputManager.Current).IsSameReferenceAs(manager);
        await Assert.That(manager.PrimaryKeyboardDevice).IsSameReferenceAs(Keyboard.PrimaryDevice);
        await Assert.That(manager.PrimaryMouseDevice).IsSameReferenceAs(Mouse.PrimaryDevice);
        await Assert.That(manager.InputProviders.Count).IsEqualTo(0);
    }

    /// <summary>The most recent input device is one of the primary devices.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MostRecentDeviceIsAPrimaryDevice()
    {
        var device = InputManager.Current.MostRecentInputDevice;
        var isPrimary = ReferenceEquals(device, Keyboard.PrimaryDevice) || ReferenceEquals(device, Mouse.PrimaryDevice);
        await Assert.That(isPrimary).IsTrue();
    }

    /// <summary>Menu mode is entered by the first site and left when the last site leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuModeTracksSitesAndRaisesOnceEachWay()
    {
        var manager = InputManager.Current;
        var first = new TestSource();
        var second = new TestSource();
        var entered = 0;
        var left = 0;
        manager.EnterMenuMode += (_, _) => entered++;
        manager.LeaveMenuMode += (_, _) => left++;
        manager.PushMenuMode(first);
        manager.PushMenuMode(second);
        await Assert.That(manager.IsInMenuMode).IsTrue();
        await Assert.That(entered).IsEqualTo(1);
        await Assert.That(() => manager.PopMenuMode(first)).Throws<InvalidOperationException>();
        manager.PopMenuMode(second);
        await Assert.That(left).IsEqualTo(0);
        manager.PopMenuMode(first);
        await Assert.That(manager.IsInMenuMode).IsFalse();
        await Assert.That(left).IsEqualTo(1);
    }

    /// <summary>The pipeline runs pre-processing, post-processing and post-notification in order and reports processing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessInputRunsPipelineInOrder()
    {
        var manager = InputManager.Current;
        var events = new List<string>();
        var preProcess = new PreProcessInputEventHandler((_, _) => events.Add(PreProcess));
        var postProcess = new ProcessInputEventHandler((_, _) => events.Add(PostProcess));
        var postNotify = new NotifyInputEventHandler((_, _) => events.Add(PostNotify));
        manager.PreProcessInput += preProcess;
        manager.PostProcessInput += postProcess;
        manager.PostNotifyInput += postNotify;
        try
        {
            var processed = manager.ProcessInput(new MouseEventArgs(Mouse.PrimaryDevice, 0));
            await Assert.That(processed).IsTrue();
        }
        finally
        {
            manager.PreProcessInput -= preProcess;
            manager.PostProcessInput -= postProcess;
            manager.PostNotifyInput -= postNotify;
        }

        await Assert.That(string.Join(",", events)).IsEqualTo($"{PreProcess},{PostProcess},{PostNotify}");
    }

    /// <summary>A cancelled input is not post-processed and is reported as not processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelledInputIsNotProcessed()
    {
        var manager = InputManager.Current;
        var postProcessed = 0;
        var cancel = new PreProcessInputEventHandler(static (_, e) => e.Cancel());
        var postProcess = new ProcessInputEventHandler((_, _) => postProcessed++);
        manager.PreProcessInput += cancel;
        manager.PostProcessInput += postProcess;
        try
        {
            var processed = manager.ProcessInput(new MouseEventArgs(Mouse.PrimaryDevice, 0));
            await Assert.That(processed).IsFalse();
        }
        finally
        {
            manager.PreProcessInput -= cancel;
            manager.PostProcessInput -= postProcess;
        }

        await Assert.That(postProcessed).IsEqualTo(0);
    }

    /// <summary>An input staged during processing is processed after the current input, once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StagedInputIsProcessedAfterTheCurrentInput()
    {
        var manager = InputManager.Current;
        var preNotified = 0;
        var notify = new NotifyInputEventHandler((_, _) => preNotified++);
        var stage = new ProcessInputEventHandler(static (_, e) => StageOnce(e));
        manager.PreNotifyInput += notify;
        manager.PostProcessInput += stage;
        try
        {
            _ = manager.ProcessInput(new MouseEventArgs(Mouse.PrimaryDevice, 0));
        }
        finally
        {
            manager.PreNotifyInput -= notify;
            manager.PostProcessInput -= stage;
        }

        await Assert.That(preNotified).IsEqualTo(ExpectedNotifications);
    }

    /// <summary>An input with a routed event is raised on the element its device targets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoutedInputIsRaisedOnTheDeviceTarget()
    {
        var border = new Border();
        border.DispatchPointerMoved(TargetPosition);
        var received = 0;
        border.MouseDown += (_, _) => received++;
        var input = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent };
        _ = InputManager.Current.ProcessInput(input);
        await Assert.That(received).IsEqualTo(1);
    }

    /// <summary>Staged item data is stored by key and removed when set to null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StagedItemDataIsKeyedAndRemovable()
    {
        var item = (StagingAreaInputItem)Activator.CreateInstance(
            typeof(StagingAreaInputItem),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [null],
            null)!;
        var key = new object();
        var value = new object();
        item.SetData(key, value);
        await Assert.That(item.GetData(key)).IsSameReferenceAs(value);
        item.SetData(key, null);
        await Assert.That(item.GetData(key)).IsNull();
    }

    /// <summary>Stages one follow-up input the first time an item is processed.</summary>
    /// <param name="e">The processing data.</param>
    private static void StageOnce(ProcessInputEventArgs e)
    {
        if (e.StagingItem.GetData(StagedKey) is not null)
        {
            return;
        }

        e.StagingItem.SetData(StagedKey, true);
        _ = e.PushInput(new MouseEventArgs(Mouse.PrimaryDevice, 0), e.StagingItem);
    }

    /// <summary>A presentation source that exists only to serve as a menu site.</summary>
    private sealed class TestSource : PresentationSource
    {
        /// <inheritdoc/>
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }
}
