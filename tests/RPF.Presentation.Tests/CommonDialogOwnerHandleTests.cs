// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using Microsoft.Win32;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks borrowed Windows owner handles without requiring a native window.</summary>
[NotInParallel]
public sealed class CommonDialogOwnerHandleTests
{
    /// <summary>The message used to identify a simulated dialog failure.</summary>
    private const string DialogFailure = "dialog failure";

    /// <summary>The owner handle captured before modal entry.</summary>
    private const int InitialHandle = 17;

    /// <summary>The replacement handle observed only after modal entry.</summary>
    private const int UpdatedHandle = 29;

    /// <summary>Windows presentation leaves the managed owner state untouched, as WPF does.</summary>
    /// <param name="initial">The initial enabled state.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task WindowsPresentationDoesNotChangeManagedOwnerEnabled(bool initial)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("This test checks the Windows WPF owner contract.");
            return;
        }

        var (during, after, events) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            owner.IsEnabled = initial;
            var events = 0;
            var during = !initial;
            owner.IsEnabledChanged += (_, _) => events++;
            _ = new ProbeDialog(_ =>
            {
                during = owner.IsEnabled;
                return true;
            }).ShowDialog(owner);
            return (during, owner.IsEnabled, events);
        });
        await Assert.That(during).IsEqualTo(initial);
        await Assert.That(after).IsEqualTo(initial);
        await Assert.That(events).IsEqualTo(0);
    }

    /// <summary>A Windows dialog does not undo an owner state change made by application code.</summary>
    /// <param name="fail">Whether the dialog throws after changing the owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WindowsPresentationPreservesOwnerChanges(bool fail)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("This test checks the Windows WPF owner contract.");
            return;
        }

        var (enabledAfter, threw) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var threw = false;
            var dialog = new ProbeDialog(_ =>
            {
                owner.IsEnabled = false;
                return fail ? throw new InvalidOperationException(DialogFailure) : true;
            });
            try
            {
                _ = dialog.ShowDialog(owner);
            }
            catch (InvalidOperationException exception) when (exception.Message == DialogFailure)
            {
                threw = true;
            }

            return (owner.IsEnabled, threw);
        });
        await Assert.That(enabledAfter).IsFalse();
        await Assert.That(threw).IsEqualTo(fail);
    }

    /// <summary>Retains the managed owner during native presentation and clears it after failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagedOwnerIsScopedToDialogPresentation()
    {
        var (during, after, restored) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var property = typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var observed = false;
            ProbeDialog? dialog = null;
            dialog = new(_ =>
            {
                observed = ReferenceEquals(property.GetValue(dialog), owner);
                throw new InvalidOperationException(DialogFailure);
            });
            try
            {
                _ = dialog.ShowDialog(owner);
            }
            catch (InvalidOperationException exception) when (exception.Message == DialogFailure)
            {
            }

            return (observed, property.GetValue(dialog), owner.IsEnabled);
        });

        await Assert.That(during).IsTrue();
        await Assert.That(after).IsNull();
        await Assert.That(restored).IsTrue();
    }

    /// <summary>Nested presentation restores the enclosing owner even when the inner call fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedPresentationRestoresOwnerAfterFailure()
    {
        var (innerOwned, outerRestored, disabledAfterInner, ownerAfter, enabledAfter) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            const int nestedDepth = 2;
            var property = typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var depth = 0;
            var innerOwned = false;
            var outerRestored = false;
            var disabledAfterInner = false;
            ProbeDialog? dialog = null;
            dialog = new(handle =>
            {
                depth++;
                if (depth == nestedDepth)
                {
                    innerOwned = ReferenceEquals(property.GetValue(dialog), owner) && owner.IsEnabled == OperatingSystem.IsWindows();
                    throw new InvalidOperationException("inner failure");
                }

                try
                {
                    _ = dialog!.ShowDialog(owner);
                }
                catch (InvalidOperationException exception) when (exception.Message == "inner failure")
                {
                    outerRestored = ReferenceEquals(property.GetValue(dialog), owner);
                    disabledAfterInner = !owner.IsEnabled;
                }

                return true;
            });
            _ = dialog.ShowDialog(owner);
            return (innerOwned, outerRestored, disabledAfterInner, property.GetValue(dialog), owner.IsEnabled);
        });

        await Assert.That(innerOwned).IsTrue();
        await Assert.That(outerRestored).IsTrue();
        await Assert.That(disabledAfterInner).IsEqualTo(!OperatingSystem.IsWindows());
        await Assert.That(ownerAfter).IsNull();
        await Assert.That(enabledAfter).IsTrue();
    }

    /// <summary>A bound owner stays disabled until the last nested dialog returns.</summary>
    /// <param name="sameDialog">Whether the inner and outer presentations share a dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedPresentationDefersOwnerBindingRefresh(bool sameDialog)
    {
        var (disabledAfterInner, enabledAfter) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var source = new Button();
            _ = BindingOperations.SetBinding(owner, UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
            var disabledAfterInner = false;
            var depth = 0;
            ProbeDialog? outer = null;
            var inner = new ProbeDialog(static handle => false);
            outer = new(handle =>
            {
                depth++;
                if (depth != 1)
                {
                    return true;
                }

                _ = (sameDialog ? outer! : inner).ShowDialog(owner);
                disabledAfterInner = !owner.IsEnabled;
                return true;
            });
            _ = outer.ShowDialog(owner);
            return (disabledAfterInner, owner.IsEnabled);
        });

        await Assert.That(disabledAfterInner).IsEqualTo(!OperatingSystem.IsWindows());
        await Assert.That(enabledAfter).IsTrue();
    }

    /// <summary>Owner restoration callbacks may open another dialog without corrupting modal scopes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerRestorationCanReenterDialog()
    {
        const int expectedRuns = 2;
        var (runs, restored, after) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var runs = 0;
            var reentered = false;
            var restored = false;
            var dialog = new ProbeDialog(handle =>
            {
                runs++;
                return true;
            });
            owner.IsEnabledChanged += (sender, args) =>
            {
                if (args.NewValue is not true || reentered)
                {
                    return;
                }

                reentered = true;
                _ = dialog.ShowDialog(owner);
                restored = owner.IsEnabled;
            };
            _ = dialog.ShowDialog(owner);
            return (runs, restored, owner.IsEnabled);
        });

        await Assert.That(runs).IsEqualTo(OperatingSystem.IsWindows() ? 1 : expectedRuns);
        await Assert.That(restored).IsEqualTo(!OperatingSystem.IsWindows());
        await Assert.That(after).IsTrue();
    }

    /// <summary>Resolves the owner handle before modal callbacks, as WPF does.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogForwardsHandleCapturedBeforeModalEntry()
    {
        var (handle, reads, enabledDuringRun, enabledAfterRun) = await RunWithOwner(new Win32Host(), (owner, host) =>
        {
            var native = (Win32Host)host;
            native.Handle = new(InitialHandle);
            ComponentDispatcher.EnterThreadModal += (_, _) => native.Handle = new(UpdatedHandle);
            var received = IntPtr.Zero;
            var enabled = true;
            var dialog = new ProbeDialog(value =>
            {
                received = value;
                enabled = owner.IsEnabled;
                return true;
            });
            _ = dialog.ShowDialog(owner);
            return (received, native.Reads, enabled, owner.IsEnabled);
        });

        await Assert.That(handle).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(enabledDuringRun).IsEqualTo(OperatingSystem.IsWindows());
        await Assert.That(enabledAfterRun).IsTrue();
    }

    /// <summary>A hidden owner with a live native window still owns the dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogAcceptsHiddenOwnerWithLiveHandle()
    {
        var (visible, open, handle, reads, enabledDuringRun, enabledAfterRun) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var native = (Win32Host)host;
            owner.Visibility = Visibility.Hidden;
            var visible = owner.IsVisible;
            var open = host.IsOpen;
            ComponentDispatcher.EnterThreadModal += (_, _) => native.Handle = new(UpdatedHandle);
            var received = IntPtr.Zero;
            var enabled = true;
            var dialog = new ProbeDialog(value =>
            {
                received = value;
                enabled = owner.IsEnabled;
                return true;
            });
            _ = dialog.ShowDialog(owner);
            return (visible, open, received, native.Reads, enabled, owner.IsEnabled);
        });

        await Assert.That(visible).IsFalse();
        await Assert.That(open).IsTrue();
        await Assert.That(handle).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(enabledDuringRun).IsEqualTo(OperatingSystem.IsWindows());
        await Assert.That(enabledAfterRun).IsTrue();
    }

    /// <summary>Captures the explicit owner before disabling it invokes application callbacks.</summary>
    /// <param name="hidden">Whether the live owner is hidden.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitOwnerHandleIsCapturedBeforeEnabledChanges(bool hidden)
    {
        var (handle, reads) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var native = (Win32Host)host;
            if (hidden)
            {
                owner.Visibility = Visibility.Hidden;
            }

            owner.IsEnabledChanged += (_, args) =>
            {
                if (args.NewValue is not false)
                {
                    return;
                }

                native.Handle = new(UpdatedHandle);
            };
            var received = IntPtr.Zero;
            var dialog = new ProbeDialog(value =>
            {
                received = value;
                return true;
            });
            _ = dialog.ShowDialog(owner);
            return (received, native.Reads);
        });

        await Assert.That(handle).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(reads).IsEqualTo(1);
    }

    /// <summary>A hidden owner needs an open host and a nonzero native handle.</summary>
    /// <param name="closeHost">Whether to close the host instead of clearing its handle.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShowDialogRejectsHiddenOwnerWithoutLiveHandle(bool closeHost)
    {
        var (failure, open, reads, ran, enabled) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            var native = (Win32Host)host;
            owner.Visibility = Visibility.Hidden;
            if (closeHost)
            {
                host.Dispose();
            }
            else
            {
                native.Handle = IntPtr.Zero;
            }

            var ran = false;
            var dialog = new ProbeDialog(_ =>
            {
                ran = true;
                return true;
            });
            Exception? failure = null;
            try
            {
                _ = dialog.ShowDialog(owner);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (failure, host.IsOpen, native.Reads, ran, owner.IsEnabled);
        });

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(open).IsEqualTo(!closeHost);
        await Assert.That(reads).IsEqualTo(closeHost ? 0 : 1);
        await Assert.That(ran).IsFalse();
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>Closing the owner during modal entry does not change the already captured owner handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogRetainsHandleCapturedBeforeOwnerCloses()
    {
        var (handle, reads, open) = await RunWithOwner(new Win32Host { Handle = new(InitialHandle) }, (owner, host) =>
        {
            ComponentDispatcher.EnterThreadModal += (_, _) => owner.Close();
            IntPtr received = new(-1);
            var dialog = new ProbeDialog(value =>
            {
                received = value;
                return false;
            });
            _ = dialog.ShowDialog(owner);
            return (received, ((Win32Host)host).Reads, host.IsOpen);
        });

        await Assert.That(handle).IsEqualTo((IntPtr)InitialHandle);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(open).IsFalse();
    }

    /// <summary>Windows rejects explicit owners without HWNDs; ownerless dialogs use the platform fallback.</summary>
    /// <param name="showOwner">Whether to supply a shown owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ShowDialogWithoutNativeCapabilityUsesPlatformFallback(bool showOwner)
    {
        var (handle, rejected, enabled, modal) = await RunWithOwner(new Host(), (owner, host) =>
        {
            IntPtr received = new(-1);
            var dialog = new ProbeDialog(value =>
            {
                received = value;
                return true;
            });
            var rejected = false;
            try
            {
                _ = dialog.ShowDialog(showOwner ? owner : null);
            }
            catch (InvalidOperationException exception) when (exception.Message == new InvalidOperationException().Message)
            {
                rejected = true;
            }

            return (received, rejected, owner.IsEnabled, ComponentDispatcher.IsThreadModal);
        });

        if (OperatingSystem.IsWindows() && showOwner)
        {
            await Assert.That(rejected).IsTrue();
            await Assert.That(handle).IsEqualTo((IntPtr)(-1));
        }
        else if (OperatingSystem.IsWindows())
        {
            await Assert.That(rejected).IsFalse();
            await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
        }
        else
        {
            await Assert.That(rejected).IsFalse();
            await Assert.That(handle).IsEqualTo(IntPtr.Zero);
        }

        await Assert.That(enabled).IsTrue();
        await Assert.That(modal).IsFalse();
    }

    /// <summary>A visible Win32 host whose HWND is zero is rejected before entering modal state on Windows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisibleOwnerWithZeroHandleFollowsPlatformPolicy()
    {
        var (rejected, ran, enabled, modal, reads) = await RunWithOwner(new Win32Host(), (owner, host) =>
        {
            var ran = false;
            var dialog = new ProbeDialog(_ =>
            {
                ran = true;
                return true;
            });
            var rejected = false;
            try
            {
                _ = dialog.ShowDialog(owner);
            }
            catch (InvalidOperationException exception) when (exception.Message == new InvalidOperationException().Message)
            {
                rejected = true;
            }

            return (rejected, ran, owner.IsEnabled, ComponentDispatcher.IsThreadModal, ((Win32Host)host).Reads);
        });

        await Assert.That(rejected).IsEqualTo(OperatingSystem.IsWindows());
        await Assert.That(ran).IsEqualTo(!OperatingSystem.IsWindows());
        await Assert.That(enabled).IsTrue();
        await Assert.That(modal).IsFalse();
        await Assert.That(reads).IsEqualTo(1);
    }

    /// <summary>A handle-provider failure still restores the managed owner and modal state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerHandleFailureRestoresModalState()
    {
        var (message, enabled, modal, ran) = await RunWithOwner(new Win32Host { FailRead = true }, (owner, host) =>
        {
            var ranDialog = false;
            var dialog = new ProbeDialog(_ =>
            {
                ranDialog = true;
                return true;
            });
            string? failure = null;
            try
            {
                _ = dialog.ShowDialog(owner);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            return (failure, owner.IsEnabled, ComponentDispatcher.IsThreadModal, ranDialog);
        });

        await Assert.That(message).IsEqualTo("handle failure");
        await Assert.That(enabled).IsTrue();
        await Assert.That(modal).IsFalse();
        await Assert.That(ran).IsFalse();
    }

    /// <summary>Creates the owner and thread-static modal state on an isolated synchronous thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="host">The optional-capability test host.</param>
    /// <param name="operation">The scenario to observe.</param>
    /// <returns>The scenario observations.</returns>
    private static Task<T> RunWithOwner<T>(IWindowHost host, Func<Window, IWindowHost, T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            PresentationRuntime.HostFactory = new HostFactory(host);
            var owner = new Window();
            try
            {
                T observation;
                try
                {
                    owner.Show();
                    observation = operation(owner, host);
                }
                finally
                {
                    try
                    {
                        owner.Close();
                    }
                    finally
                    {
                        PresentationRuntime.HostFactory = previous;
                    }
                }

                completion.SetResult(observation);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>A dialog that observes the protected owner argument.</summary>
    /// <param name="operation">The simulated native operation.</param>
    private sealed class ProbeDialog(Func<IntPtr, bool> operation) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner) => operation(hwndOwner);
    }

    /// <summary>Supplies the test host.</summary>
    /// <param name="host">The host to attach.</param>
    private sealed class HostFactory(IWindowHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>A host with managed lifecycle only.</summary>
    private sealed class Host : IWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }
    }

    /// <summary>Composes lifecycle behavior with an observable borrowed HWND.</summary>
    private sealed class Win32Host : IWin32WindowHost
    {
        /// <summary>The managed lifecycle.</summary>
        private readonly Host _host = new();

        /// <inheritdoc />
        public bool IsOpen => _host.IsOpen;

        /// <inheritdoc />
        public bool Topmost { get => _host.Topmost; set => _host.Topmost = value; }

        /// <inheritdoc />
        IntPtr IWin32WindowHost.WindowHandle
        {
            get
            {
                Reads++;
                return FailRead ? throw new InvalidOperationException("handle failure") : Handle;
            }
        }

        /// <summary>Gets or sets the currently borrowed HWND.</summary>
        internal IntPtr Handle { get; set; }

        /// <summary>Gets or sets whether reading the HWND fails.</summary>
        internal bool FailRead { get; set; }

        /// <summary>Gets the number of handle reads.</summary>
        internal int Reads { get; private set; }

        /// <inheritdoc />
        public void Show() => _host.Show();

        /// <inheritdoc />
        public void Dispose() => _host.Dispose();

        /// <inheritdoc />
        public void Pump() => _host.Pump();

        /// <inheritdoc />
        public void Invalidate() => _host.Invalidate();
    }
}
