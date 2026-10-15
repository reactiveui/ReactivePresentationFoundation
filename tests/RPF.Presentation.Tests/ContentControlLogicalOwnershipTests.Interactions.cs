// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks actual binding ownership and dedicated physical foreign-thread rejection.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>The finite completion and thread-reap bound.</summary>
    private const int ForeignTimeoutSeconds = 10;

    /// <summary>The three content writes and three nonvisual-context operations.</summary>
    private const int ForeignOperationCount = 6;

    /// <summary>Binding updates adopt their actual values; an ordinary content write retires the expression and its source listener.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task BindingTransfersAndLocalRetirementPreserveActualLogicalMembership()
    {
        var first = new ContentNode();
        var next = new ContentNode();
        var local = new ContentNode();
        var obsolete = new ContentNode();
        var source = new ContentSource { Value = first };
        var owner = new ObservedContent();
        var expression = owner.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ContentSource.Value)) { Source = source });
        var attached = ReferenceEquals(first.Parent, owner) && source.Listeners > 0;
        source.Value = next;
        var transferred = first.Parent is null && ReferenceEquals(next.Parent, owner) && IsSingle(owner.Read(), next);
        var sameBinding = ReferenceEquals(owner.GetBindingExpression(ContentControl.ContentProperty), expression);
        owner.Content = local;
        source.Value = obsolete;
        var retired = owner.GetBindingExpression(ContentControl.ContentProperty) is null && source.Listeners == 0;
        var current = HasCurrentLogicalMember(owner, local);
        var removed = next.Parent is null && obsolete.Parent is null;
        await Assert.That(attached && transferred && sameBinding).IsTrue();
        await Assert.That(retired && current && removed).IsTrue();
    }

    /// <summary>Content writes and nonvisual context/event mutations reject a proven different physical thread.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task DedicatedForeignThreadCannotMutateContentOrNonvisualContextSubscriptions()
    {
        var owner = new ObservedContent();
        var firstContext = new object();
        var nextContext = new object();
        owner.DataContext = firstContext;
        var child = new ContentNode();
        owner.Content = child;
        var events = new Counter();
        DependencyPropertyChangedEventHandler handler = (_, _) => events.Value++;
        child.DataContextChanged += handler;
        var hookCount = owner.Log.Changes.Count;
        var ownerThread = Environment.CurrentManagedThreadId;
        Action[] operations =
        [
            () => owner.Content = child,
            () => owner.Content = null,
            () => owner.Content = new(),
            () => child.DataContext = new(),
            () => child.DataContextChanged += handler,
            () => child.DataContextChanged -= handler,
        ];
        var observed = RunOnForeignThread(operations);
        var noMutation = ReferenceEquals(owner.Content, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, firstContext);
        var noHook = owner.Log.Changes.Count == hookCount && events.Value == 0;
        owner.DataContext = nextContext;
        var subscriptionUnchanged = events.Value == 1 && ReferenceEquals(child.DataContext, nextContext);
        child.DataContextChanged -= handler;
        await Assert.That(observed.ThreadId != ownerThread).IsTrue();
        await Assert.That(observed.Errors.Length).IsEqualTo(ForeignOperationCount);
        await Assert.That(AllForeignCallsRejected(observed.Errors)).IsTrue();
        await Assert.That(noMutation && noHook && subscriptionUnchanged).IsTrue();
    }

    /// <summary>Executes only the requested real mutations on a distinct physical thread and reaps it before owner observations.</summary>
    /// <param name="operations">The actual owner-created mutations.</param>
    /// <returns>The physical identity and original failures.</returns>
    private static ForeignObservation RunOnForeignThread(Action[] operations)
    {
        var observation = new ForeignCase();
        var worker = new Thread(() => CompleteForeignCalls(operations, observation)) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(ForeignTimeoutSeconds)))
        {
            throw new TimeoutException("The content ownership worker did not stop.");
        }

        if (observation.Error is { } failure)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return observation.Result;
    }

    /// <summary>Preserves worker exceptions rather than allowing an unhandled background-thread failure.</summary>
    /// <param name="operations">The actual requested mutations.</param>
    /// <param name="observation">The result read only after the physical worker has joined.</param>
    private static void CompleteForeignCalls(Action[] operations, ForeignCase observation)
    {
        try
        {
            var errors = new Exception?[operations.Length];
            for (var index = 0; index < operations.Length; index++)
            {
                errors[index] = Capture(operations[index]);
            }

            observation.Result = new(Environment.CurrentManagedThreadId, errors);
        }
        catch (Exception exception)
        {
            observation.Error = exception;
        }
    }

    /// <summary>Observes the current logical member at the original binding-result capture point.</summary>
    /// <param name="owner">The actual current content owner.</param>
    /// <param name="content">The expected real logical child.</param>
    /// <returns>Whether the original three identity observations match.</returns>
    private static bool HasCurrentLogicalMember(ObservedContent owner, ContentNode content) =>
        ReferenceEquals(owner.Content, content) && ReferenceEquals(content.Parent, owner) && IsSingle(owner.Read(), content);

    /// <summary>Requires the exact access-error type for every requested real mutation.</summary>
    /// <param name="errors">The independently captured actual failures.</param>
    /// <returns>Whether all operations rejected access.</returns>
    private static bool AllForeignCallsRejected(Exception?[] errors)
    {
        foreach (var error in errors)
        {
            if (error?.GetType() != typeof(InvalidOperationException))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures physical-thread identity and all actual worker failures.</summary>
    /// <param name="ThreadId">The actual worker identity.</param>
    /// <param name="Errors">The original failure for each operation.</param>
    private readonly record struct ForeignObservation(int ThreadId, Exception?[] Errors);

    /// <summary>Retains results until the real worker is reaped before owner-thread observations.</summary>
    private sealed class ForeignCase
    {
        /// <summary>Gets or sets the original worker failure.</summary>
        internal Exception? Error { get; set; }

        /// <summary>Gets or sets all actual worker observations.</summary>
        internal ForeignObservation Result { get; set; }
    }

    /// <summary>Publishes actual source changes and exposes real listener retirement.</summary>
    private sealed class ContentSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the actual bound source object.</summary>
        public object? Value
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Gets actual source listener registrations.</summary>
        internal int Listeners => PropertyChanged?.GetInvocationList().Length ?? 0;
    }
}
