// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF initialization getter metadata and owner-thread hook behavior.</summary>
public sealed class UIElementIsVisibleParityInitializationGetterTests
{
    /// <summary>The maximum time allowed for a sequential worker operation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>IsInitialized has WPF's direct advanced editor-browsability attribute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsInitializedHasAdvancedEditorBrowsableMetadata()
    {
        const int expectedAttributes = 1;
        var property = typeof(FrameworkElement).GetProperty(nameof(FrameworkElement.IsInitialized), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var count = 0;
        EditorBrowsableState? state = null;
        foreach (var attribute in property.GetCustomAttributes<EditorBrowsableAttribute>(inherit: false))
        {
            count++;
            state = attribute.State;
        }

        await Assert.That(count).IsEqualTo(expectedAttributes);
        await Assert.That(state).IsEqualTo(EditorBrowsableState.Advanced);
    }

    /// <summary>Sequential foreign threads can read the published initialization state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadReadsBeforeAndAfterOwnerInitialization()
    {
        var element = new FrameworkElement();
        bool? before = null;
        bool? after = null;
        var first = RunOnWorker(() => before = element.IsInitialized);
        (bool Joined, Exception? Failure) second = default;
        if (first.Joined && first.Failure is null)
        {
            element.BeginInit();
            element.EndInit();
            second = RunOnWorker(() => after = element.IsInitialized);
        }

        await Assert.That(first.Joined).IsTrue();
        await Assert.That(first.Failure).IsNull();
        await Assert.That(before == false).IsTrue();
        await Assert.That(second.Joined).IsTrue();
        await Assert.That(second.Failure).IsNull();
        await Assert.That(after == true).IsTrue();
    }

    /// <summary>The owner hook accepts null and forwards the original null event argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedHookForwardsNullEventArgument()
    {
        const int expectedCalls = 1;
        var withoutHandler = new HookElement();
        var noHandlerFailure = CaptureFailure(withoutHandler.InvokeNull);
        var withHandler = new HookElement();
        var calls = 0;
        var senderMatches = false;
        EventArgs? observed = EventArgs.Empty;
        withHandler.Initialized += (sender, args) =>
        {
            calls++;
            senderMatches = ReferenceEquals(sender, withHandler);
            observed = args;
        };
        var handlerFailure = CaptureFailure(withHandler.InvokeNull);
        var initialized = withHandler.IsInitialized;

        await Assert.That(noHandlerFailure).IsNull();
        await Assert.That(handlerFailure).IsNull();
        await Assert.That(calls).IsEqualTo(expectedCalls);
        await Assert.That(senderMatches).IsTrue();
        await Assert.That(observed).IsNull();
        await Assert.That(initialized).IsFalse();
    }

    /// <summary>The protected hook still enforces its existing owner-thread guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedHookRejectsForeignThread()
    {
        var element = new HookElement();
        var worker = RunOnWorker(element.InvokeNull);
        bool? initialized = worker.Joined ? element.IsInitialized : null;

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(initialized == false).IsTrue();
    }

    /// <summary>Runs an operation on a worker without concurrent owner-thread access.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the worker completed and its captured exception.</returns>
    private static (bool Joined, Exception? Failure) RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = CaptureFailure(action)) { IsBackground = true };
        thread.Start();
        return (thread.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)), failure);
    }

    /// <summary>Captures a synchronous failure for later assertion.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception, or null if it completed.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes the protected initialization hook to the owning thread.</summary>
    private sealed class HookElement : FrameworkElement
    {
        /// <summary>Invokes the hook with the WPF-permitted null argument.</summary>
        internal void InvokeNull() => OnInitialized(null!);
    }
}
