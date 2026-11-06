// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks independent dialog owner input and close leases without native UI.</summary>
[NotInParallel]
public sealed class CommonItemDialogInputModalTests
{
    /// <summary>The number of nested modal scopes exercised by the tests.</summary>
    private const int NestedScopeCount = 2;

    /// <summary>An input-only host keeps the managed enabled state through nested scopes and exceptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InputOnlyHostPreservesEnabledStateAndReleasesNestedLeases()
    {
        var host = new InputHost();
        var result = WithOwner(host, owner =>
        {
            var changes = 0;
            owner.IsEnabledChanged += (_, _) => changes++;
            var innerDepth = 0;
            var innerEnabled = false;
            var outerDepthAfterFailure = 0;
            var failure = new InvalidOperationException("nested dialog failure");
            Exception? observed = null;
            var accepted = Run(owner, () =>
            {
                try
                {
                    _ = Run(owner, () =>
                    {
                        innerDepth = host.Depth;
                        innerEnabled = owner.IsEnabled;
                        throw failure;
                    });
                }
                catch (InvalidOperationException exception)
                {
                    observed = exception;
                }

                outerDepthAfterFailure = host.Depth;
                return true;
            });
            return (accepted, innerDepth, innerEnabled, outerDepthAfterFailure, host.Depth, host.Entered, host.Released,
                changes, observed, failure, owner.IsEnabled);
        });

        await Assert.That(result.accepted).IsTrue();
        await Assert.That(result.innerDepth).IsEqualTo(NestedScopeCount);
        await Assert.That(result.innerEnabled).IsTrue();
        await Assert.That(result.outerDepthAfterFailure).IsEqualTo(1);
        await Assert.That(result.Depth).IsEqualTo(0);
        await Assert.That(result.Entered).IsEqualTo(NestedScopeCount);
        await Assert.That(result.Released).IsEqualTo(NestedScopeCount);
        await Assert.That(result.changes).IsEqualTo(0);
        await Assert.That(result.observed).IsSameReferenceAs(result.failure);
        await Assert.That(result.IsEnabled).IsTrue();
    }

    /// <summary>A null input lease falls back to disabling and restoring the managed owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableInputLeaseRestoresNestedOwnerAfterFailure()
    {
        var host = new InputHost { Available = false };
        var result = WithOwner(host, owner =>
        {
            var outerEnabled = true;
            var innerEnabled = true;
            var afterInnerEnabled = true;
            var failure = new InvalidOperationException("nested dialog failure");
            Exception? observed = null;
            _ = Run(owner, () =>
            {
                outerEnabled = owner.IsEnabled;
                try
                {
                    _ = Run(owner, () =>
                    {
                        innerEnabled = owner.IsEnabled;
                        throw failure;
                    });
                }
                catch (InvalidOperationException exception)
                {
                    observed = exception;
                }

                afterInnerEnabled = owner.IsEnabled;
                return false;
            });
            return (outerEnabled, innerEnabled, afterInnerEnabled, owner.IsEnabled, host.Entered, observed, failure);
        });

        await Assert.That(result.outerEnabled).IsFalse();
        await Assert.That(result.innerEnabled).IsFalse();
        await Assert.That(result.afterInnerEnabled).IsFalse();
        await Assert.That(result.IsEnabled).IsTrue();
        await Assert.That(result.Entered).IsEqualTo(NestedScopeCount);
        await Assert.That(result.observed).IsSameReferenceAs(result.failure);
    }

    /// <summary>An owner that starts disabled stays disabled with either kind of input host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledOwnerRemainsDisabled()
    {
        var host = new InputHost();
        var result = WithOwner(host, owner =>
        {
            owner.IsEnabled = false;
            var duringInputLease = true;
            _ = Run(owner, () =>
            {
                duringInputLease = owner.IsEnabled;
                return true;
            });
            var afterInputLease = owner.IsEnabled;
            host.Available = false;
            var duringFallback = true;
            _ = Run(owner, () =>
            {
                duringFallback = owner.IsEnabled;
                return true;
            });
            return (duringInputLease, afterInputLease, duringFallback, owner.IsEnabled);
        });

        await Assert.That(result.duringInputLease).IsFalse();
        await Assert.That(result.afterInputLease).IsFalse();
        await Assert.That(result.duringFallback).IsFalse();
        await Assert.That(result.IsEnabled).IsFalse();
    }

    /// <summary>A close-protection lease is released when acquiring the input lease fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InputAcquisitionFailureReleasesCloseLease()
    {
        var host = new ThrowingInputHost();
        var result = WithOwner(host, owner =>
        {
            Exception? observed = null;
            try
            {
                _ = Run(owner, static () => true);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            return (host.Released, observed, host.Failure, owner.IsEnabled);
        });

        await Assert.That(result.Released).IsEqualTo(1);
        await Assert.That(result.observed).IsSameReferenceAs(result.Failure);
        await Assert.That(result.IsEnabled).IsTrue();
    }

    /// <summary>Executes the item-dialog owner scope with a fake operation.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="operation">The fake dialog operation.</param>
    /// <returns>The operation result.</returns>
    private static bool Run(Window owner, Func<bool> operation)
    {
        var method = typeof(CommonItemDialog).GetMethod("RunWithOwnerModal", BindingFlags.Static | BindingFlags.NonPublic)!;
        try
        {
            return (bool)method.Invoke(null, [owner, operation])!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Creates an owner backed by a fake host for one synchronous operation.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="host">The fake host.</param>
    /// <param name="operation">The owner operation.</param>
    /// <returns>The captured result.</returns>
    private static T WithOwner<T>(IWindowHost host, Func<Window, T> operation)
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory(host);
        var owner = new Window();
        try
        {
            owner.Show();
            return operation(owner);
        }
        finally
        {
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Supplies the fake host.</summary>
    /// <param name="host">The host.</param>
    private sealed class HostFactory(IWindowHost host) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Provides input leases without implementing close protection.</summary>
    private sealed class InputHost : IDialogInputModalHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets or sets whether input suppression is available.</summary>
        internal bool Available { get; set; } = true;

        /// <summary>Gets the number of requests.</summary>
        internal int Entered { get; private set; }

        /// <summary>Gets the number of released leases.</summary>
        internal int Released { get; private set; }

        /// <summary>Gets the number of active leases.</summary>
        internal int Depth { get; private set; }

        /// <inheritdoc/>
        public IDisposable? EnterDialogInputModal()
        {
            Entered++;
            if (!Available)
            {
                return null;
            }

            Depth++;
            return new Lease(() =>
            {
                Depth--;
                Released++;
            });
        }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Pump() { }
    }

    /// <summary>Throws while acquiring input after acquiring close protection.</summary>
    private sealed class ThrowingInputHost : IDialogInputModalHost, IDialogModalHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the input failure.</summary>
        internal InvalidOperationException Failure { get; } = new("input failure");

        /// <summary>Gets the number of released close leases.</summary>
        internal int Released { get; private set; }

        /// <inheritdoc/>
        public IDisposable? EnterDialogInputModal() => throw Failure;

        /// <inheritdoc/>
        public IDisposable? EnterDialogModal() => new Lease(() => Released++);

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Pump() { }
    }

    /// <summary>Releases a fake lease.</summary>
    /// <param name="release">The release action.</param>
    private sealed class Lease(Action release) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => release();
    }
}
