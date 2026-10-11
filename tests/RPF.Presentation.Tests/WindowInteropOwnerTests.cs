// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native owner of a window through interop helpers.</summary>
[NotInParallel]
public sealed class WindowInteropOwnerTests
{
    /// <summary>The test window handle.</summary>
    private const int TestHandle = 42;

    /// <summary>The initial test owner handle.</summary>
    private const int FirstOwner = 101;

    /// <summary>The replacement test owner handle.</summary>
    private const int SecondOwner = 202;

    /// <summary>The scenario timeout.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>Owner state belongs to the window, not an individual helper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerIsSharedByHelpersBeforeAndAfterHostCreation()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var other = new WindowInteropHelper(window);
            var initial = helper.Owner;
            helper.Owner = (IntPtr)FirstOwner;
            var before = other.Owner;
            var handle = other.EnsureHandle();
            var applied = factory.Host.Owner;
            other.Owner = (IntPtr)SecondOwner;
            var after = helper.Owner;
            return (initial, before, handle, applied, after, hostOwner: factory.Host.Owner);
        });

        await Assert.That(result.initial).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.before).IsEqualTo((IntPtr)FirstOwner);
        await Assert.That(result.handle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.applied).IsEqualTo((IntPtr)FirstOwner);
        await Assert.That(result.after).IsEqualTo((IntPtr)SecondOwner);
        await Assert.That(result.hostOwner).IsEqualTo((IntPtr)SecondOwner);
    }

    /// <summary>Owner changes and clearing reach an already prepared host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingAndClearingOwnerUpdatesPreparedHost()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            _ = helper.EnsureHandle();
            helper.Owner = (IntPtr)FirstOwner;
            var first = factory.Host.Owner;
            helper.Owner = (IntPtr)SecondOwner;
            var second = factory.Host.Owner;
            helper.Owner = IntPtr.Zero;
            return (first, second, cleared: factory.Host.Owner, stored: helper.Owner);
        });

        await Assert.That(result.first).IsEqualTo((IntPtr)FirstOwner);
        await Assert.That(result.second).IsEqualTo((IntPtr)SecondOwner);
        await Assert.That(result.cleared).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.stored).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Setting an owner in source initialization updates the prepared host before Show.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInitializedCanChangeOwnerBeforeShow()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            helper.Owner = (IntPtr)FirstOwner;
            var before = IntPtr.Zero;
            window.SourceInitialized += (_, _) =>
            {
                before = factory.Host.Owner;
                helper.Owner = (IntPtr)SecondOwner;
            };
            window.Show();
            return (before, after: factory.Host.Owner, helper.Owner, factory.Host.ShowCount);
        });

        await Assert.That(result.before).IsEqualTo((IntPtr)FirstOwner);
        await Assert.That(result.after).IsEqualTo((IntPtr)SecondOwner);
        await Assert.That(result.Owner).IsEqualTo((IntPtr)SecondOwner);
        await Assert.That(result.ShowCount).IsEqualTo(1);
    }

    /// <summary>The helper checks dispatcher access when reading and writing owner state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerRequiresWindowThread()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            helper.Owner = (IntPtr)FirstOwner;
            Exception? readFailure = null;
            Exception? writeFailure = null;
            var worker = new Thread(() =>
            {
                try
                {
                    _ = helper.Owner;
                }
                catch (Exception exception)
                {
                    readFailure = exception;
                }

                try
                {
                    helper.Owner = (IntPtr)SecondOwner;
                }
                catch (Exception exception)
                {
                    writeFailure = exception;
                }
            }) { IsBackground = true };
            worker.Start();
            var completed = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
            return (completed, readFailure, writeFailure, owner: helper.Owner);
        });

        await Assert.That(result.completed).IsTrue();
        await Assert.That(result.readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(result.writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(result.owner).IsEqualTo((IntPtr)FirstOwner);
    }

    /// <summary>A changed native owner clears managed ownership only after source creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeOwnerChangeAfterCreationClearsManagedOwner()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var owner = new Window();
            owner.Show();
            window.Owner = owner;
            helper.Owner = (IntPtr)FirstOwner;
            var before = window.Owner;
            _ = helper.EnsureHandle();
            helper.Owner = (IntPtr)SecondOwner;
            var after = window.Owner;
            var ownedCount = owner.OwnedWindows.Count;
            window.Close();
            owner.Close();
            return (owner, before, after, ownedCount);
        });

        await Assert.That(result.before).IsSameReferenceAs(result.owner);
        await Assert.That(result.after).IsNull();
        await Assert.That(result.ownedCount).IsEqualTo(0);
    }

    /// <summary>A hidden owner with an initialized native source can own another window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenWindowWithHandleCanBeManagedOwner()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            var owner = new Window();
            var handle = new WindowInteropHelper(owner).EnsureHandle();
            var visible = owner.IsVisible;
            window.Owner = owner;
            var assigned = window.Owner;
            var count = owner.OwnedWindows.Count;
            window.Close();
            owner.Close();
            return (owner, assigned, handle, visible, count);
        });

        await Assert.That(result.handle).IsEqualTo((IntPtr)TestHandle);
        await Assert.That(result.visible).IsFalse();
        await Assert.That(result.assigned).IsSameReferenceAs(result.owner);
        await Assert.That(result.count).IsEqualTo(1);
    }

    /// <summary>Closing the window does not prevent access to the stored owner value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerCanBeReadAndChangedAfterClose()
    {
        var result = await RunScenario(static (window, helper, factory) =>
        {
            helper.Owner = (IntPtr)FirstOwner;
            window.Close();
            var before = helper.Owner;
            helper.Owner = (IntPtr)SecondOwner;
            return (before, after: helper.Owner);
        });

        await Assert.That(result.before).IsEqualTo((IntPtr)FirstOwner);
        await Assert.That(result.after).IsEqualTo((IntPtr)SecondOwner);
    }

    /// <summary>Runs a scenario on its own dispatcher thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="scenario">The scenario to observe.</param>
    /// <returns>The scenario observations.</returns>
    private static Task<T> RunScenario<T>(Func<Window, WindowInteropHelper, HostFactory, T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            var factory = new HostFactory(new Host());
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            try
            {
                var result = scenario(window, new(window), factory);
                window.Close();
                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Supplies an already-open, unshown host.</summary>
    /// <param name="host">The supplied host.</param>
    private sealed class HostFactory(Host host) : IPresentationHostFactory, IHiddenWindowHostFactory
    {
        /// <summary>Gets the supplied host.</summary>
        internal Host Host { get; } = host;

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Host;

        /// <inheritdoc />
        public IWindowHost? CreateHidden(Window window) => Host;
    }

    /// <summary>Records native owner changes without using a platform window.</summary>
    private sealed class Host : IWin32WindowHost, IWin32WindowOwnerHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        IntPtr IWin32WindowHost.WindowHandle => (IntPtr)TestHandle;

        /// <summary>Gets the most recently applied owner.</summary>
        internal IntPtr Owner { get; private set; }

        /// <summary>Gets the number of show calls.</summary>
        internal int ShowCount { get; private set; }

        /// <inheritdoc />
        public void SetOwner(IntPtr owner) => Owner = owner;

        /// <inheritdoc />
        public void Show() => ShowCount++;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}
