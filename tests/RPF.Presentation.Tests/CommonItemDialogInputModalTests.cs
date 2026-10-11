// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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

    /// <summary>A direct owner assignment during the fallback must survive its restoration.</summary>
    /// <param name="throwFromDialog">Whether the nested operation fails.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FallbackPreservesExplicitDisabledOwnerChange(bool throwFromDialog)
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var failure = new InvalidOperationException("dialog failure");
            Exception? observed = null;
            var isCurrentAfterWrite = true;
            try
            {
                _ = Run(owner, () =>
                {
                    owner.IsEnabled = false;
                    isCurrentAfterWrite = System.Windows.DependencyPropertyHelper.GetValueSource(owner, UIElement.IsEnabledProperty).IsCurrent;
                    return throwFromDialog ? throw failure : true;
                });
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            return (owner.IsEnabled, isCurrentAfterWrite, observed, failure);
        });

        await Assert.That(result.isCurrentAfterWrite).IsFalse();
        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(ReferenceEquals(result.observed, result.failure)).IsEqualTo(throwFromDialog);
    }

    /// <summary>An application current-value write must not be replaced by fallback cleanup.</summary>
    /// <param name="nested">Whether the write occurs inside a nested dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FallbackPreservesApplicationCurrentValue(bool nested)
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            _ = Run(owner, () => RunCurrentValueScenario(owner, nested));
            return owner.IsEnabled;
        });

        await Assert.That(result).IsFalse();
    }

    /// <summary>A current-value write reentered from fallback disable keeps its ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesReentrantApplicationCurrentValue()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            owner.IsEnabledChanged += (_, args) => WriteCurrentOnNotification(owner, args);
            _ = Run(owner, static () => true);
            return owner.IsEnabled;
        });

        await Assert.That(result).IsFalse();
    }

    /// <summary>A bound owner's application current value is not reset by the cleanup refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesBoundApplicationCurrentValue()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var source = new Button();
            var binding = BindingOperations.SetBinding(owner, UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
            _ = Run(owner, () => SetDisabledCurrentValue(owner));
            return (owner.IsEnabled, binding, Current: BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty));
        });

        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(result.Current).IsSameReferenceAs(result.binding);
    }

    /// <summary>A current write from restoration notification survives the binding refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesCurrentWriteDuringBoundRestoration()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var source = new Button();
            var binding = BindingOperations.SetBinding(owner, UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
            owner.IsEnabledChanged += (_, args) => WriteCurrentOnEnabled(owner, args);
            _ = Run(owner, static () => true);
            return (owner.IsEnabled, binding, Current: BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty));
        });

        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(result.Current).IsSameReferenceAs(result.binding);
    }

    /// <summary>Reentry from restoration starts an independent modal scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackRestorationAllowsReentrantDialog()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var reentered = false;
            var enabledInNested = true;
            owner.IsEnabledChanged += (_, args) =>
                ReenterOnEnabled(owner, args, ref reentered, ref enabledInNested);
            _ = Run(owner, static () => true);
            return (reentered, enabledInNested, owner.IsEnabled);
        });

        await Assert.That(result.reentered).IsTrue();
        await Assert.That(result.enabledInNested).IsFalse();
        await Assert.That(result.IsEnabled).IsTrue();
    }

    /// <summary>Writes to another property do not cancel the fallback restoration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnrelatedCurrentValueDoesNotReplaceFallback()
    {
        const double expectedWidth = 123;
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            _ = Run(owner, () =>
            {
                owner.SetCurrentValue(FrameworkElement.WidthProperty, expectedWidth);
                return true;
            });
            return (owner.IsEnabled, owner.Width);
        });

        await Assert.That(result.IsEnabled).IsTrue();
        await Assert.That(result.Width).IsEqualTo(expectedWidth);
    }

    /// <summary>Recomputing the same enabled value retains the fallback's ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackRestoresAfterCoercion()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            _ = Run(owner, () =>
            {
                owner.CoerceValue(UIElement.IsEnabledProperty);
                return true;
            });
            return owner.IsEnabled;
        });

        await Assert.That(result).IsTrue();
    }

    /// <summary>A nested dialog disables an owner re-enabled by application code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedFallbackDisablesReenabledOwner()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var duringNested = true;
            var afterNested = false;
            _ = Run(owner, () =>
            {
                owner.SetCurrentValue(UIElement.IsEnabledProperty, true);
                _ = Run(owner, () =>
                {
                    duringNested = owner.IsEnabled;
                    return true;
                });
                afterNested = owner.IsEnabled;
                return true;
            });
            return (duringNested, afterNested, owner.IsEnabled);
        });

        await Assert.That(result.duringNested).IsFalse();
        await Assert.That(result.afterNested).IsTrue();
        await Assert.That(result.IsEnabled).IsTrue();
    }

    /// <summary>An extension hook may call the base setter more than once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackRestoresWhenOverrideCallsBaseTwice()
    {
        var result = WithOwner(
            new InputHost { Available = false },
            static owner =>
            {
                _ = Run(owner, static () => true);
                return owner.IsEnabled;
            },
            static () => new DoubleCurrentValueWindow());

        await Assert.That(result).IsTrue();
    }

    /// <summary>An override can write an unrelated property before forwarding the tracked write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackRestoresWhenOverrideWritesAnotherProperty()
    {
        var result = WithOwner(
            new InputHost { Available = false },
            static owner =>
            {
                _ = Run(owner, static () => true);
                return owner.IsEnabled;
            },
            static () => new OtherPropertyCurrentValueWindow());

        await Assert.That(result).IsTrue();
    }

    /// <summary>A throwing disable notification still restores the accepted fallback value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingDisableNotificationRestoresFallback()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var failure = new InvalidOperationException("disable notification");
            Exception? observed = null;
            owner.IsEnabledChanged += (_, args) => ThrowOnDisabled(args, failure);
            try
            {
                _ = Run(owner, static () => true);
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            return (owner.IsEnabled, observed, failure);
        });

        await Assert.That(result.IsEnabled).IsTrue();
        await Assert.That(result.observed).IsSameReferenceAs(result.failure);
    }

    /// <summary>A nested fallback leaves an application write in force after both scopes unwind.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedFallbackPreservesExplicitOwnerChange()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var afterInner = true;
            _ = Run(owner, () =>
            {
                _ = Run(owner, () =>
                {
                    owner.IsEnabled = false;
                    return true;
                });
                afterInner = owner.IsEnabled;
                return true;
            });
            return (afterInner, owner.IsEnabled);
        });

        await Assert.That(result.afterInner).IsFalse();
        await Assert.That(result.IsEnabled).IsFalse();
    }

    /// <summary>A host without the optional interface preserves an explicit owner write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainHostPreservesExplicitOwnerChange()
    {
        var result = WithOwner(new PlainHost(), owner =>
        {
            _ = Run(owner, () =>
            {
                owner.IsEnabled = false;
                return true;
            });
            return owner.IsEnabled;
        });

        await Assert.That(result).IsFalse();
    }

    /// <summary>A local write reentered from the initial disable notification also survives.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesReentrantOwnerChange()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var notifications = 0;
            owner.IsEnabledChanged += (_, args) =>
            {
                notifications++;
                WriteDisabledOnNotification(owner, args);
            };
            _ = Run(owner, static () => true);
            return (owner.IsEnabled, notifications);
        });

        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(result.notifications).IsEqualTo(1);
    }

    /// <summary>A binding update made during fallback survives and the expression remains attached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesBindingUpdate()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            var source = new Button();
            var binding = BindingOperations.SetBinding(owner, UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
            _ = Run(owner, () =>
            {
                source.IsEnabled = false;
                return true;
            });
            return (owner.IsEnabled, binding, Current: BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty));
        });

        await Assert.That(result.IsEnabled).IsFalse();
        await Assert.That(result.Current).IsSameReferenceAs(result.binding);
    }

    /// <summary>An initially disabled owner can be explicitly enabled while a fallback dialog runs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FallbackPreservesExplicitEnabledOwnerChange()
    {
        var result = WithOwner(new InputHost { Available = false }, owner =>
        {
            owner.IsEnabled = false;
            _ = Run(owner, () =>
            {
                owner.IsEnabled = true;
                return true;
            });
            return owner.IsEnabled;
        });

        await Assert.That(result).IsTrue();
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

    /// <summary>Writes the disabled value during the fallback's first notification.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="args">The enabled-state change.</param>
    private static void WriteDisabledOnNotification(Window owner, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not false)
        {
            return;
        }

        owner.IsEnabled = false;
    }

    /// <summary>Writes a current value from the fallback's disable notification.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="args">The enabled-state change.</param>
    private static void WriteCurrentOnNotification(Window owner, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not false)
        {
            return;
        }

        owner.SetCurrentValue(UIElement.IsEnabledProperty, false);
    }

    /// <summary>Changes the current value when fallback restoration enables the owner.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="args">The enabled-state change.</param>
    private static void WriteCurrentOnEnabled(Window owner, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not true)
        {
            return;
        }

        owner.SetCurrentValue(UIElement.IsEnabledProperty, false);
    }

    /// <summary>Enters a second dialog when the outer restore publishes enabled state.</summary>
    /// <param name="owner">The dialog owner.</param>
    /// <param name="args">The enabled-state change.</param>
    /// <param name="reentered">Whether reentry already happened.</param>
    /// <param name="enabledInNested">The nested operation's observed state.</param>
    private static void ReenterOnEnabled(Window owner, DependencyPropertyChangedEventArgs args, ref bool reentered, ref bool enabledInNested)
    {
        if (reentered || args.NewValue is not true)
        {
            return;
        }

        reentered = true;
        var nestedEnabled = true;
        _ = Run(owner, () =>
        {
            nestedEnabled = owner.IsEnabled;
            return true;
        });
        enabledInNested = nestedEnabled;
    }

    /// <summary>Throws from an enabled-state disable notification.</summary>
    /// <param name="args">The enabled-state change.</param>
    /// <param name="failure">The expected exception.</param>
    private static void ThrowOnDisabled(DependencyPropertyChangedEventArgs args, Exception failure)
    {
        if (args.NewValue is not false)
        {
            return;
        }

        throw failure;
    }

    /// <summary>Writes an application current value without changing the value source.</summary>
    /// <param name="owner">The dialog owner.</param>
    /// <returns>True to accept the fake dialog.</returns>
    private static bool SetDisabledCurrentValue(Window owner)
    {
        owner.SetCurrentValue(UIElement.IsEnabledProperty, false);
        return true;
    }

    /// <summary>Writes the current value directly or through a nested modal scope.</summary>
    /// <param name="owner">The dialog owner.</param>
    /// <param name="nested">Whether to enter a nested scope.</param>
    /// <returns>True to accept the fake dialog.</returns>
    private static bool RunCurrentValueScenario(Window owner, bool nested) =>
        nested ? Run(owner, () => SetDisabledCurrentValue(owner)) : SetDisabledCurrentValue(owner);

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
    /// <param name="createOwner">An optional owner factory.</param>
    /// <returns>The captured result.</returns>
    private static T WithOwner<T>(IWindowHost host, Func<Window, T> operation, Func<Window>? createOwner = null)
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory(host);
        var owner = createOwner?.Invoke() ?? new Window();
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

    /// <summary>Exercises repeated base calls from the RPF virtual extension hook.</summary>
    private sealed class DoubleCurrentValueWindow : Window
    {
        /// <inheritdoc/>
        protected override void SetCurrentValueCore(DependencyProperty dp, object value)
        {
            base.SetCurrentValueCore(dp, value);
            if (!ReferenceEquals(dp, UIElement.IsEnabledProperty))
            {
                return;
            }

            base.SetCurrentValueCore(dp, value);
        }
    }

    /// <summary>Exercises an unrelated base call before forwarding the current write.</summary>
    private sealed class OtherPropertyCurrentValueWindow : Window
    {
        /// <inheritdoc/>
        protected override void SetCurrentValueCore(DependencyProperty dp, object value)
        {
            const double otherWidth = 123;
            if (ReferenceEquals(dp, UIElement.IsEnabledProperty))
            {
                base.SetCurrentValueCore(FrameworkElement.WidthProperty, otherWidth);
            }

            base.SetCurrentValueCore(dp, value);
        }
    }

    /// <summary>Supplies the fake host.</summary>
    /// <param name="host">The host.</param>
    private sealed class HostFactory(IWindowHost host) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Provides only the required window host capability.</summary>
    private sealed class PlainHost : IWindowHost
    {
        /// <summary>The minimal host implementation.</summary>
        private readonly InputHost _host = new();

        /// <inheritdoc/>
        public bool IsOpen => _host.IsOpen;

        /// <inheritdoc/>
        public bool Topmost { get => _host.Topmost; set => _host.Topmost = value; }

        /// <inheritdoc/>
        public void Show() => _host.Show();

        /// <inheritdoc/>
        public void Dispose() => _host.Dispose();

        /// <inheritdoc/>
        public void Invalidate() => _host.Invalidate();

        /// <inheritdoc/>
        public void Pump() => _host.Pump();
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
