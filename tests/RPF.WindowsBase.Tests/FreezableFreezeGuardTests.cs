// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks callback cleanup and bounded reentry for RPF freeze extensions.</summary>
public sealed class FreezableFreezeGuardTests
{
    /// <summary>Bounds deterministic foreign-thread admission coordination.</summary>
    private const int WaitSeconds = 5;

    /// <summary>A failed fallback capture releases its active-node registration before a caught retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedFallbackCaptureAllowsProtectedRetry()
    {
        var child = new FallbackNode();
        _ = child.GetValue(FallbackNode.ValueProperty);
        var expected = new InvalidOperationException("Fallback read failed.");
        var first = true;
        child.OnRead = () =>
        {
            if (!first)
            {
                return;
            }

            first = false;
            throw expected;
        };
        var owner = new RetryNode(child);

        var result = owner.CanFreeze;

        await Assert.That(result).IsTrue();
        await Assert.That(owner.CaughtFailure).IsSameReferenceAs(expected);
        await Assert.That(child.IsFrozen).IsFalse();
    }

    /// <summary>Fallback capture participates in the same no-progress guard as virtual hooks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackCaptureReentryIsBoundedAndCanRecover()
    {
        var owner = new FallbackNode();
        _ = owner.GetValue(FallbackNode.ValueProperty);
        owner.OnRead = () => _ = owner.CanFreeze;
        Exception? failure = null;
        try
        {
            _ = owner.CanFreeze;
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        owner.OnRead = null;
        owner.Freeze();

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(owner.IsFrozen).IsTrue();
    }

    /// <summary>A foreign writer that resumes after dispatcher detachment must observe the frozen publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignWriteAdmissionChecksPublicationAfterAccessValidation()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var node = new AdmissionNode(entered, release, Environment.CurrentManagedThreadId);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                node.Assign();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        var reachedValidation = entered.Wait(TimeSpan.FromSeconds(WaitSeconds));
        if (reachedValidation)
        {
            node.Freeze();
        }

        release.Set();
        var finished = thread.Join(TimeSpan.FromSeconds(WaitSeconds));

        await Assert.That(reachedValidation && finished).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(node.Value).IsEqualTo(0);
    }

    /// <summary>Detached readers cannot repopulate mutable observations while publication is incomplete.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompletePublicationReadsDoNotTrackMutableObservations()
    {
        var node = new FallbackNode();
        var expected = node.GetValue(FallbackNode.ValueProperty);
        node.Freeze();
        var publicationField = typeof(Freezable).GetField("_publication", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var publication = publicationField.GetValue(node)!;
        var publicationType = typeof(Freezable).GetNestedType("FreezePublication", BindingFlags.NonPublic)!;
        var completion = publicationType.GetField("_completed", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var observationsField = typeof(Freezable).GetField("_readValues", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var observations = (Dictionary<DependencyProperty, object?>)observationsField.GetValue(node)!;
        object? actual = null;
        Exception? failure = null;

        // Recreate the completed-snapshot/detached-dispatcher state immediately before Complete.
        completion.SetValue(publication, false);
        try
        {
            var reader = new Thread(() =>
            {
                try
                {
                    actual = node.GetValue(FallbackNode.ValueProperty);
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            });
            reader.Start();
            reader.Join();
        }
        finally
        {
            completion.SetValue(publication, true);
        }

        await Assert.That(failure).IsNull();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(observations.Count).IsEqualTo(0);
    }

    /// <summary>Exposes a getter-backed reference observed before callback-sensitive capture.</summary>
    private sealed class FallbackNode : Freezable
    {
        /// <summary>Identifies the RPF fallback property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(FallbackNode));

        /// <summary>The shareable scalar supplied by the fallback.</summary>
        private readonly object _value = new();

        /// <summary>Gets or sets the callback run while resolving the observed fallback.</summary>
        internal Action? OnRead { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FallbackNode();

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
        {
            if (!ReferenceEquals(dependencyProperty, ValueProperty))
            {
                return base.ResolveFallbackValue(dependencyProperty);
            }

            OnRead?.Invoke();
            return _value;
        }
    }

    /// <summary>Retries the protected helper after catching the first feasibility failure.</summary>
    /// <param name="child">The callback-producing child.</param>
    private sealed class RetryNode(Freezable child) : Freezable
    {
        /// <summary>Gets the first callback failure caught by the owner.</summary>
        internal Exception? CaughtFailure { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new RetryNode(child);

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (!isChecking)
            {
                return Freeze(child, isChecking: false);
            }

            try
            {
                _ = Freeze(child, isChecking: true);
            }
            catch (InvalidOperationException exception)
            {
                CaughtFailure = exception;
            }

            return Freeze(child, isChecking: true);
        }
    }

    /// <summary>Coordinates a foreign access check with the owner's immutable publication.</summary>
    /// <param name="entered">Signals that the foreign access validation has begun.</param>
    /// <param name="release">Allows the foreign validation to continue after freezing.</param>
    /// <param name="ownerThreadId">The identity of the owning test thread.</param>
    private sealed class AdmissionNode(ManualResetEventSlim entered, ManualResetEventSlim release, int ownerThreadId) : Freezable
    {
        /// <summary>Stores the guarded CLR value.</summary>
        private int _value;

        /// <summary>Gets the guarded value.</summary>
        internal int Value
        {
            get
            {
                ReadPreamble();
                return _value;
            }
        }

        /// <inheritdoc/>
        protected override bool IsReadAccessThreadIndependent
        {
            get
            {
                if (Environment.CurrentManagedThreadId != ownerThreadId)
                {
                    entered.Set();
                    _ = release.Wait(TimeSpan.FromSeconds(WaitSeconds));
                }

                return base.IsReadAccessThreadIndependent;
            }
        }

        /// <summary>Attempts one ordinary CLR-field mutation.</summary>
        internal void Assign()
        {
            WritePreamble();
            _value = 1;
            WritePostscript();
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new AdmissionNode(entered, release, ownerThreadId);
    }
}
