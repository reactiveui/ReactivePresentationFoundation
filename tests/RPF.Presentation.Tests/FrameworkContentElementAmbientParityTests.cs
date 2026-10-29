// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF FrameworkContentElement ambient resource availability.</summary>
public sealed class FrameworkContentElementAmbientParityTests
{
    /// <summary>Bounds the sequential foreign-thread observation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>Only the exact Resources name is conditional, without creating resources or initializing the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamesDoNotAllocateResourcesOrInitialize()
    {
        var element = new FrameworkContentElement();
        var initializedCalls = 0;
        element.Initialized += (_, _) => initializedCalls++;
        var field = GetResourceField();
        var before = field.GetValue(element);
        var beforeInitialized = element.IsInitialized;
        IQueryAmbient query = element;
        var resourceAvailable = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        var lowerCase = query.IsAmbientPropertyAvailable("resources");
        var unknown = query.IsAmbientPropertyAvailable("other");
        var noName = query.IsAmbientPropertyAvailable(null!);
        var after = field.GetValue(element);
        var afterInitialized = element.IsInitialized;

        await Assert.That(before).IsNull();
        await Assert.That(resourceAvailable).IsFalse();
        await Assert.That(lowerCase).IsTrue();
        await Assert.That(unknown).IsTrue();
        await Assert.That(noName).IsTrue();
        await Assert.That(after).IsNull();
        await Assert.That(beforeInitialized).IsFalse();
        await Assert.That(afterInitialized).IsFalse();
        await Assert.That(initializedCalls).IsEqualTo(0);
    }

    /// <summary>Existing empty, local, merged, cleared and null resources produce the WPF availability state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceAvailabilityTracksLocalAndMergedCollections()
    {
        var element = new FrameworkContentElement();
        IQueryAmbient query = element;
        element.Resources = new();
        var empty = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        element.Resources["local"] = "value";
        var local = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        element.Resources.Clear();
        var cleared = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        element.Resources.MergedDictionaries.Add(new());
        var emptyMerged = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        element.Resources.MergedDictionaries.Clear();
        var clearedMerged = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        element.Resources = null!;
        var assignedNull = query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
        var fieldAfterNull = GetResourceField().GetValue(element);

        await Assert.That(empty).IsFalse();
        await Assert.That(local).IsTrue();
        await Assert.That(cleared).IsFalse();
        await Assert.That(emptyMerged).IsTrue();
        await Assert.That(clearedMerged).IsFalse();
        await Assert.That(assignedNull).IsFalse();
        await Assert.That(fieldAfterNull).IsNull();
    }

    /// <summary>Sequential foreign queries can inspect stable ambient state without invoking Resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadQueriesDoNotCreateResources()
    {
        var fresh = new FrameworkContentElement();
        var populated = new FrameworkContentElement();
        populated.Resources["local"] = "value";
        var freshResources = true;
        var populatedResources = false;
        var unknown = false;
        var noName = false;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                freshResources = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
                populatedResources = ((IQueryAmbient)populated).IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources));
                unknown = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable("other");
                noName = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable(null!);
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
        var freshField = GetResourceField().GetValue(fresh);
        var initialized = fresh.IsInitialized;

        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(freshResources).IsFalse();
        await Assert.That(populatedResources).IsTrue();
        await Assert.That(unknown).IsTrue();
        await Assert.That(noName).IsTrue();
        await Assert.That(freshField).IsNull();
        await Assert.That(initialized).IsFalse();
    }

    /// <summary>Returns the backing field without invoking the allocating public getter.</summary>
    /// <returns>The local resource field.</returns>
    private static FieldInfo GetResourceField() =>
        typeof(FrameworkContentElement).GetField("_resources", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("The local resources field is missing.");
}
