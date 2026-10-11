// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.Tests;

/// <summary>Checks actual storage certificates across callback failure and reentrant replacement.</summary>
public sealed class ReactivePropertyCommitTests
{
    /// <summary>The outer assignment used by callback probes.</summary>
    private const int OuterValue = 1;

    /// <summary>The independent assignment made by a nested callback.</summary>
    private const int NestedValue = 2;

    /// <summary>Bounds completion of the foreign-thread access probe.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>Validation rejection and exceptions reset a reused certificate before any store write.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task ValidationFailureDoesNotCertifyAWrite()
    {
        var store = new ReactivePropertyStore();
        var expected = new InvalidOperationException("Validator failure");
        var property = new ReactiveProperty<int>("CommitValidation", 0, value => value != NestedValue ? value != OuterValue : throw expected);
        var committed = true;
        var rejected = Capture(() => store.SetValue(property, OuterValue, ref committed));
        Check(rejected is ArgumentException && !committed && !store.HasLocalValue(property), "Rejected validation must not certify or create local storage.");
        committed = true;
        var thrown = Capture(() => store.SetValue(property, NestedValue, ref committed));
        Check(ReferenceEquals(thrown, expected) && !committed && store.GetValue(property) == 0, "Thrown validation must preserve the original error and reset the certificate.");
        return Task.CompletedTask;
    }

    /// <summary>Equality executes after raw storage and cannot hide a completed write when it throws.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task EqualityFailureRetainsTheActualWriteCertificate()
    {
        var expected = new InvalidOperationException("Equality failure");
        var previous = new EqualityValue(() => throw expected);
        var next = new EqualityValue(null);
        var property = new ReactiveProperty<EqualityValue>("CommitEquality", previous);
        var store = new ReactivePropertyStore();
        var committed = false;
        var error = Capture(() => store.SetValue(property, next, ref committed));
        Check(ReferenceEquals(error, expected) && committed, "Post-write equality failure must preserve the original exception and certify storage.");
        Check(ReferenceEquals(store.GetValue(property), next), "The exact new instance must remain in raw storage after equality throws.");
        return Task.CompletedTask;
    }

    /// <summary>An early observer exception occurs after the certificate and new value are visible.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task ObserverFailureRetainsTheActualWriteCertificate()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("CommitObserver", 0);
        var expected = new InvalidOperationException("Observer failure");
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(_ => throw expected));
        var committed = false;
        var error = Capture(() => store.SetValue(property, OuterValue, ref committed));
        Check(ReferenceEquals(error, expected) && committed && store.GetValue(property) == OuterValue, "An observer failure must not roll back or conceal the actual write.");
        return Task.CompletedTask;
    }

    /// <summary>A nested validation write cannot certify an outer assignment rejected before its own write.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task NestedValidationWriteDoesNotCertifyRejectedOuterWrite()
    {
        var store = new ReactivePropertyStore();
        ReactiveProperty<int>? property = null;
        var nestedCommitted = false;
        property = new("CommitNestedValidation", 0, value =>
        {
            if (value != OuterValue)
            {
                return true;
            }

            store.SetValue(property!, NestedValue, ref nestedCommitted);
            return false;
        });
        var committed = true;
        var error = Capture(() => store.SetValue(property, OuterValue, ref committed));
        Check(error is ArgumentException && !committed && nestedCommitted, "The certificate belongs to this invocation, independently of nested validation writes.");
        Check(store.GetValue(property) == NestedValue, "The completed nested write must survive the rejected outer assignment.");
        return Task.CompletedTask;
    }

    /// <summary>The certificate reports a write even when a synchronous observer immediately supersedes it.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task NestedObserverReplacementDoesNotRevokeOuterWrite()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("CommitNestedObserver", 0);
        var nestedCommitted = false;
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change =>
        {
            if (change.NewValue != OuterValue)
            {
                return;
            }

            store.SetValue(property, NestedValue, ref nestedCommitted);
        }));
        var committed = false;
        store.SetValue(property, OuterValue, ref committed);
        Check(committed && nestedCommitted && store.GetValue(property) == NestedValue, "A completed write certificate is not proof that its value remains current.");
        return Task.CompletedTask;
    }

    /// <summary>Equal assignment still writes local storage even though effective observers remain silent.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task EqualAssignmentCertifiesStorageWithoutNotification()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("CommitEqual", 0);
        var notifications = 0;
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(_ => notifications++));
        var committed = false;
        store.SetValue(property, 0, ref committed);
        Check(committed && store.HasLocalValue(property) && notifications == 0, "Raw assignment and notification are separate outcomes even for equal defaults.");
        return Task.CompletedTask;
    }

    /// <summary>Foreign-thread rejection resets a caller's previously true certificate before access validation.</summary>
    /// <returns>The completed synchronous assertions.</returns>
    [Test]
    public Task ForeignThreadRejectionResetsTheCertificate()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("CommitForeignThread", 0);
        var committed = true;
        Exception? error = null;
        var worker = new Thread(() => error = Capture(() => store.SetValue(property, OuterValue, ref committed)));
        worker.Start();
        Check(worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "Foreign-thread access rejection must complete within the bounded worker window.");
        Check(error is InvalidOperationException && !committed && !store.HasLocalValue(property), "Failed owner access must reset the certificate without touching storage.");
        return Task.CompletedTask;
    }

    /// <summary>Captures the actual callback exception without changing its identity.</summary>
    /// <param name="action">The real store operation.</param>
    /// <returns>The exception, or null on success.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>Checks independently observed storage and exception outcomes.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">The violated requirement.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Provides a real caller-owned equality callback after storage.</summary>
    /// <param name="comparing">The optional caller callback invoked during equality.</param>
    private sealed class EqualityValue(Action? comparing)
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            comparing?.Invoke();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Invokes an actual reactive subscriber callback.</summary>
    /// <typeparam name="T">The change value type.</typeparam>
    /// <param name="next">The callback invoked by the store.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}
