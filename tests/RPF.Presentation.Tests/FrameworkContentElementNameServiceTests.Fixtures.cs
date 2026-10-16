// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides bounded callback fixtures without product observation fields.</summary>
public sealed partial class FrameworkContentElementNameServiceTests
{
    /// <summary>The finite physical thread wait.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>The hostile getter sentinel prevents a regression from hanging the test process.</summary>
    private const int SentinelReads = 12;

    /// <summary>Reads the existing own RPF context revision solely to demonstrate the adversarial invariant.</summary>
    private static readonly Func<FrameworkContentElement, ulong> ReadVersion =
        typeof(FrameworkContentElement).GetProperty("LogicalParentVersion", BindingFlags.Instance | BindingFlags.NonPublic)?.GetMethod?.CreateDelegate<Func<FrameworkContentElement, ulong>>()
        ?? throw new InvalidOperationException("The RPF context revision getter is required for this fixture.");

    /// <summary>Invokes the selected real public name service.</summary>
    /// <param name="target">The actual content receiver.</param>
    /// <param name="operation">The test operation identifier.</param>
    /// <returns>The lookup result, or null after a mutation.</returns>
    private static object? InvokeNameOperation(FrameworkContentElement target, int operation)
    {
        if (operation == FindOperation)
        {
            return target.FindName(ValueName);
        }

        if (operation == RegisterOperation)
        {
            target.RegisterName(ValueName, new());
            return null;
        }

        if (operation == UnregisterOperation)
        {
            target.UnregisterName(ValueName);
            return null;
        }

        throw new ArgumentOutOfRangeException(nameof(operation));
    }

    /// <summary>Captures an original callback error without changing its identity.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original error or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Runs a finite background operation and preserves unexpected thread error identity.</summary>
    /// <param name="action">The foreign operation.</param>
    private static void OnForeign(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = Capture(action)) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            throw new TimeoutException("The foreign name-service fixture did not complete.");
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>An ordinary custom content type uses the inherited canonical method.</summary>
    private sealed class InheritedContent : FrameworkContentElement
    {
        /// <summary>Forwards a nullable name to the inherited oblivious API.</summary>
        /// <param name="name">The requested registration.</param>
        /// <returns>The actual inherited lookup result.</returns>
        internal object Resolve(string? name) => FindName(name);
    }

    /// <summary>Provides explicit callback policies rather than another product scope implementation.</summary>
    private sealed class ControlledScope : INameScope
    {
        /// <summary>Gets the controlled lookup.</summary>
        internal Func<string?, object?>? Find { get; init; }

        /// <summary>Gets the controlled registration.</summary>
        internal Action<string?, object?>? Register { get; init; }

        /// <summary>Gets the controlled removal.</summary>
        internal Action<string?>? Unregister { get; init; }

        /// <inheritdoc/>
        public object? FindName(string? name) => Find?.Invoke(name);

        /// <inheritdoc/>
        public void RegisterName(string? name, object? scopedElement) => Register?.Invoke(name, scopedElement);

        /// <inheritdoc/>
        public void UnregisterName(string? name) => Unregister?.Invoke(name);
    }

    /// <summary>Injects real RPF optional value-read callbacks only for the scope property.</summary>
    private sealed class HookSpan : Span
    {
        /// <summary>Gets or sets the controlled scope getter callback.</summary>
        internal Action? ScopeRead { get; set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (ReferenceEquals(dp, NameScope.NameScopeProperty))
            {
                ScopeRead?.Invoke();
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Counts the real receiver DP read without replacing its base value behavior.</summary>
    private sealed class HookRun : Run
    {
        /// <summary>Gets or sets the controlled scope getter callback.</summary>
        internal Action? ScopeRead { get; set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (ReferenceEquals(dp, NameScope.NameScopeProperty))
            {
                ScopeRead?.Invoke();
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Rotates valid acyclic ancestry while preserving each observed node's own parent and revision.</summary>
    private sealed class RotationScene
    {
        /// <summary>Whether initial collection construction has completed.</summary>
        private readonly bool _armed;

        /// <summary>The next node whose getter will rotate ownership.</summary>
        private char _expected = 'B';

        /// <summary>Whether incidental reads caused by ownership callbacks should be ignored.</summary>
        private bool _rotating;

        /// <summary>Initializes a new instance of the <see cref="RotationScene"/> class.</summary>
        internal RotationScene()
        {
            A.Inlines.Add(Receiver);
            B.Inlines.Add(A);
            C.Inlines.Add(B);
            Receiver.ScopeRead = RecordReceiver;
            A.ScopeRead = () => Observe(A, 'A');
            B.ScopeRead = () => Observe(B, 'B');
            C.ScopeRead = () => Observe(C, 'C');
            _armed = true;
        }

        /// <summary>Gets the real public method receiver, which always stays under A.</summary>
        internal HookRun Receiver { get; } = new();

        /// <summary>Gets the first rotating owner.</summary>
        internal HookSpan A { get; } = new();

        /// <summary>Gets the second rotating owner.</summary>
        internal HookSpan B { get; } = new();

        /// <summary>Gets the third rotating owner.</summary>
        internal HookSpan C { get; } = new();

        /// <summary>Gets the bounded diagnostic sentinel, which successful product calls never reach.</summary>
        internal InvalidOperationException Sentinel { get; } = new("Twelve scope reads: finite hostile fixture sentinel.");

        /// <summary>Gets the observed local ownership invariants.</summary>
        internal List<ScopeRead> Reads { get; } = [];

        /// <summary>Gets the actual Span read order.</summary>
        internal StringBuilder Order { get; } = new();

        /// <summary>Gets the total actual scope DP reads including the receiver.</summary>
        internal int ScopeQueries { get; private set; }

        /// <summary>Records the actual receiver read outside parenting callbacks.</summary>
        private void RecordReceiver()
        {
            if (!_armed || _rotating)
            {
                return;
            }

            ScopeQueries++;
        }

        /// <summary>Mutates a finite graph without changing the currently observed node's own parent.</summary>
        /// <param name="current">The current getter owner.</param>
        /// <param name="label">The current node label.</param>
        private void Observe(HookSpan current, char label)
        {
            if (!_armed || _rotating)
            {
                return;
            }

            ScopeQueries++;
            var before = current.Parent;
            var versionBefore = ReadVersion(current);
            var receiverBefore = Receiver.Parent;
            var receiverVersion = ReadVersion(Receiver);
            if (Reads.Count + 1 == SentinelReads)
            {
                Record(current, label, before, versionBefore, receiverBefore, receiverVersion);
                throw Sentinel;
            }

            if (Reads.Count == 0 && label == 'A')
            {
                Record(current, label, before, versionBefore, receiverBefore, receiverVersion);
                return;
            }

            if (label != _expected)
            {
                throw new InvalidOperationException("Unexpected finite-fixture rotation order.");
            }

            _rotating = true;
            try
            {
                if (label == 'B')
                {
                    _ = B.Inlines.Remove(A);
                    A.Inlines.Add(C);
                    _expected = 'C';
                }
                else if (label == 'C')
                {
                    _ = C.Inlines.Remove(B);
                    B.Inlines.Add(A);
                    _expected = 'A';
                }
                else
                {
                    _ = A.Inlines.Remove(C);
                    C.Inlines.Add(B);
                    _expected = 'B';
                }
            }
            finally
            {
                _rotating = false;
            }

            Record(current, label, before, versionBefore, receiverBefore, receiverVersion);
        }

        /// <summary>Captures the existing local revisions without creating a product observation API.</summary>
        /// <param name="current">The observed node.</param>
        /// <param name="label">The node label.</param>
        /// <param name="before">Its parent before the callback.</param>
        /// <param name="versionBefore">Its revision before the callback.</param>
        /// <param name="receiverBefore">The receiver's original parent.</param>
        /// <param name="receiverVersion">The receiver's original revision.</param>
        private void Record(HookSpan current, char label, DependencyObject? before, ulong versionBefore, DependencyObject? receiverBefore, ulong receiverVersion)
        {
            var stable = ReferenceEquals(before, current.Parent) && versionBefore == ReadVersion(current) &&
                ReferenceEquals(receiverBefore, A) && ReferenceEquals(Receiver.Parent, A) && receiverVersion == ReadVersion(Receiver);
            Reads.Add(new(stable));
            _ = Order.Append(label);
        }
    }

    /// <summary>Records whether the read node and original receiver preserved their local ownership revisions.</summary>
    /// <param name="Stable">Whether every local ownership check remained unchanged.</param>
    private sealed record ScopeRead(bool Stable);
}
