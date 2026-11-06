// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible binding validation contracts and source-update behavior.</summary>
public sealed partial class BindingValidationTests
{
    /// <summary>Verifies an explicit notification rule does not override the disabled WPF convenience flag.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitNotifyDataErrorRuleHonorsDisabledFlag()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var binding = new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            ValidatesOnNotifyDataErrors = false,
        };
        binding.ValidationRules.Add(new NotifyDataErrorValidationRule());
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        source.SetErrors(FirstError);

        await Assert.That(source.SubscriberCount).IsEqualTo(0);
        await Assert.That(expression.ValidationErrors).IsNull();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies multiple notification errors use stable per-error deltas.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifyDataErrorsMergeAndPublishOnlyActualDeltas()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            NotifyOnValidationError = true,
        });

        source.SetErrors(FirstError, SecondError);
        var retainedView = expression.ValidationErrors!;
        var repeatedView = expression.ValidationErrors!;
        var retainedFirst = retainedView[0];
        var repeatedFirst = repeatedView[0];
        var firstContent = expression.ValidationErrors![0].ErrorContent;
        var secondContent = expression.ValidationErrors![1].ErrorContent;
        var retained = expression.ValidationErrors![1];
        source.SetErrors(SecondError);
        var afterRemoval = expression.ValidationErrors![0];
        var retainedViewCountAfterRemoval = retainedView.Count;
        var actionCount = actions.Count;
        source.RaiseErrorsChanged();
        var unchangedActionCount = actions.Count;
        source.SetErrors();
        var retainedViewCountAfterClear = retainedView.Count;
        var actionsThroughClear = actions.ToArray();
        source.SetErrors("new lifetime");
        var retainedViewCountAfterReAdd = retainedView.Count;
        source.SetErrors();

        await Assert.That(retained).IsSameReferenceAs(afterRemoval);
        await Assert.That(repeatedView).IsNotSameReferenceAs(retainedView);
        await Assert.That(repeatedFirst).IsSameReferenceAs(retainedFirst);
        await Assert.That(firstContent).IsEqualTo(FirstError);
        await Assert.That(secondContent).IsEqualTo(SecondError);
        await Assert.That(retainedViewCountAfterRemoval).IsEqualTo(1);
        await Assert.That(retainedViewCountAfterClear).IsEqualTo(0);
        await Assert.That(retainedViewCountAfterReAdd).IsEqualTo(0);
        await Assert.That(actionCount).IsEqualTo(ExpectedDeltaActionCount);
        await Assert.That(unchangedActionCount).IsEqualTo(actionCount);
        await Assert.That(actionsThroughClear).IsEquivalentTo([
            ValidationErrorEventAction.Added,
            ValidationErrorEventAction.Added,
            ValidationErrorEventAction.Removed,
            ValidationErrorEventAction.Removed]);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(expression.ValidationErrors).IsNull();
    }

    /// <summary>Verifies notification reordering and duplicate reduction preserve WPF error identities.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifyDataErrorIdentityMatchesWpfDeltas()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
        });
        source.SetErrors(FirstError, SecondError);
        var first = expression.ValidationErrors![0];
        var second = expression.ValidationErrors![1];
        source.SetErrors(SecondError, FirstError);
        var reorderedFirst = expression.ValidationErrors![0];
        var reorderedSecond = expression.ValidationErrors![1];

        source.SetErrors(DuplicateError, DuplicateError);
        var duplicateToRetain = expression.ValidationErrors![1];
        source.SetErrors(DuplicateError);

        await Assert.That(reorderedFirst).IsSameReferenceAs(first);
        await Assert.That(reorderedSecond).IsSameReferenceAs(second);
        await Assert.That(expression.ValidationErrors![0]).IsSameReferenceAs(duplicateToRetain);
    }

    /// <summary>Verifies an error-free notification refresh cannot erase a custom-rule failure.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotificationRefreshPreservesIndependentRuleFailure()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var binding = new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(new AlwaysInvalidRule("custom failure"));
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        expression.UpdateSource();
        var failure = expression.ValidationError;
        source.RaiseErrorsChanged();

        await Assert.That(failure).IsNotNull();
        await Assert.That(expression.ValidationError).IsSameReferenceAs(failure);
        await Assert.That(Validation.GetErrors(target)).Contains(failure!);
    }

    /// <summary>Verifies stale notification errors retire before later target and source rules can fail.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotificationErrorsRefreshBeforeStagedRuleFailures()
    {
        var targetSource = new NotifyErrorModel { Value = ReadyValue };
        var targetRule = new MutableRule(ValidationStep.RawProposedValue, true);
        var targetBinding = new Binding(nameof(NotifyErrorModel.Value)) { Source = targetSource };
        targetBinding.ValidationRules.Add(targetRule);
        var target = new TextBox();
        var targetExpression = target.SetBinding(TextBox.TextProperty, targetBinding);
        targetSource.SetErrors("stale target error");
        targetSource.SetErrorsSilently();
        targetRule.IsValid = false;
        targetExpression.UpdateTarget();

        var sourceModel = new NotifyErrorModel { Value = ReadyValue };
        var sourceRule = new MutableRule(ValidationStep.UpdatedValue);
        var sourceBinding = new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = sourceModel,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        sourceBinding.ValidationRules.Add(sourceRule);
        var sourceTarget = new TextBox();
        var sourceExpression = sourceTarget.SetBinding(TextBox.TextProperty, sourceBinding);
        sourceModel.SetErrors("stale source error");
        sourceModel.SetErrorsSilently();
        sourceRule.IsValid = false;
        sourceTarget.SetCurrentValue(TextBox.TextProperty, AcceptedValue);
        sourceExpression.UpdateSource();

        await Assert.That(targetExpression.ValidationErrors).HasSingleItem();
        await Assert.That(targetExpression.ValidationError!.ErrorContent).IsEqualTo(MutableFailure);
        await Assert.That(sourceExpression.ValidationErrors).HasSingleItem();
        await Assert.That(sourceExpression.ValidationError!.ErrorContent).IsEqualTo(MutableFailure);
    }

    /// <summary>Verifies entity errors reported by the current bound value are merged into target state.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BoundValueNotificationErrorsAreObserved()
    {
        var source = new NotifyValueHolder();
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(NotifyValueHolder.Child))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        source.Child.SetErrors(ChildEntityError);

        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo(ChildEntityError);
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsTrue();
    }

    /// <summary>Verifies a self-referential provider contributes both property and entity notification errors.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SelfReferentialNotifyProviderMergesPropertyAndEntityErrors()
    {
        var source = new SelfNotifyErrorModel();
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(SelfNotifyErrorModel.Self))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        source.SetErrors(FirstError, SecondError);
        var propertyError = expression.ValidationErrors![0];
        source.SetErrors(FirstError, "refreshed entity");

        await Assert.That(source.SubscriberCount).IsEqualTo(1);
        await Assert.That(expression.ValidationErrors).Count().IsEqualTo(AggregatedErrorCount);
        await Assert.That(expression.ValidationErrors![0]).IsSameReferenceAs(propertyError);
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo(FirstError);
        await Assert.That(expression.ValidationErrors![1].ErrorContent).IsEqualTo("refreshed entity");
    }

    /// <summary>Verifies replacement during an invoke-before-store add accessor cannot leave a stale subscription.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReentrantNotifyRegistrationPublishesSlotBeforeApplicationCallback()
    {
        var retired = new ReentrantRegistrationNotifyModel(FirstError);
        var current = new ReentrantRegistrationNotifyModel(SecondError);
        var source = new ReentrantNotifyValueHolder(retired);
        retired.BeforeStore = () => source.Value = current;
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ReentrantNotifyValueHolder.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        await Assert.That(retired.SubscriberCount).IsEqualTo(0);
        await Assert.That(current.SubscriberCount).IsEqualTo(1);
        await Assert.That(target.Content).IsSameReferenceAs(current);
        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo(SecondError);
    }

    /// <summary>Verifies OneTime bindings snapshot only property-owner notification errors without subscribing.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OneTimeNotificationErrorsMatchWpfSnapshotSemantics()
    {
        var owner = new NotifyErrorModel { Value = ReadyValue };
        owner.SetErrorsSilently(FirstError);
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = owner,
            Mode = BindingMode.OneTime,
        });
        var initialQueryCount = owner.QueryCount;

        owner.SetErrorsSilently(SecondError);
        owner.RaiseErrorsChanged();

        var holder = new NotifyValueHolder();
        holder.Child.SetErrorsSilently(ChildEntityError);
        var valueTarget = new ContentControl();
        var valueExpression = valueTarget.SetBinding(ContentControl.ContentProperty, new Binding(nameof(NotifyValueHolder.Child))
        {
            Source = holder,
            Mode = BindingMode.OneTime,
        });

        await Assert.That(target.Text).IsEqualTo(ReadyValue);
        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo(FirstError);
        await Assert.That(owner.QueryCount).IsEqualTo(initialQueryCount);
        await Assert.That(owner.SubscriberCount).IsEqualTo(0);
        await Assert.That(valueExpression.ValidationErrors).IsNull();
        await Assert.That(holder.Child.QueryCount).IsEqualTo(0);
        await Assert.That(holder.Child.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Verifies OneWayToSource bindings retain one owner-error snapshot without observing either source.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OneWayToSourceNotificationErrorsMatchWpfSnapshotSemantics()
    {
        var owner = new NotifyErrorModel { Value = ReadyValue };
        owner.SetErrorsSilently(FirstError);
        var target = new TextBox { Text = AcceptedValue };
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = owner,
            Mode = BindingMode.OneWayToSource,
        });
        var initialQueryCount = owner.QueryCount;

        owner.SetErrorsSilently(SecondError);
        target.SetCurrentValue(TextBox.TextProperty, "next");
        expression.UpdateSource();

        var holder = new NotifyValueHolder();
        holder.Child.SetErrorsSilently(ChildEntityError);
        var initialChild = holder.Child;
        var valueTarget = new ContentControl { Content = initialChild };
        var valueExpression = valueTarget.SetBinding(ContentControl.ContentProperty, new Binding(nameof(NotifyValueHolder.Child))
        {
            Source = holder,
            Mode = BindingMode.OneWayToSource,
            FallbackValue = initialChild,
        });

        await Assert.That(owner.Value).IsEqualTo("next");
        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo(FirstError);
        await Assert.That(owner.QueryCount).IsEqualTo(initialQueryCount);
        await Assert.That(owner.SubscriberCount).IsEqualTo(0);
        await Assert.That(holder.Child).IsSameReferenceAs(initialChild);
        await Assert.That(valueExpression.ValidationErrors).IsNull();
        await Assert.That(initialChild.QueryCount).IsEqualTo(0);
        await Assert.That(initialChild.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Verifies every owner notification refreshes errors without republishing unchanged payloads.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifyOwnerRefreshesEveryPropertyNameWithoutUnchangedDeltas()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
            NotifyOnValidationError = true,
        });
        source.SetErrorsSilently(FirstError);
        var initialQueryCount = source.QueryCount;

        source.RaiseErrorsChanged("Unrelated");
        var retainedError = expression.ValidationErrors![0];
        source.RaiseErrorsChanged(null);
        source.RaiseErrorsChanged(string.Empty);

        await Assert.That(source.QueryCount).IsEqualTo(initialQueryCount + ExpectedDeltaActionCount);
        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0]).IsSameReferenceAs(retainedError);
        await Assert.That(actions).IsEquivalentTo([ValidationErrorEventAction.Added]);
    }

    /// <summary>Verifies reentrant event removal cannot retain an intermediate bound-value subscription.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReentrantNotifySubscriptionReplacementKeepsLatestValue()
    {
        var source = new NotifyValueHolder();
        var first = source.Child;
        var intermediate = new NotifyErrorModel { Value = "intermediate" };
        var final = new NotifyErrorModel { Value = "final" };
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(NotifyValueHolder.Child))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        first.OnRemove = () => source.Child = final;

        source.Child = intermediate;
        final.SetError("final entity error");

        await Assert.That(target.Content).IsSameReferenceAs(final);
        await Assert.That(first.SubscriberCount).IsEqualTo(0);
        await Assert.That(intermediate.SubscriberCount).IsEqualTo(0);
        await Assert.That(final.SubscriberCount).IsEqualTo(1);
        await Assert.That(expression.ValidationErrors).HasSingleItem();
        await Assert.That(expression.ValidationErrors![0].ErrorContent).IsEqualTo("final entity error");
    }

    /// <summary>Verifies failed notification enumeration preserves the previously published errors.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ThrowingNotifyQueryPreservesPreviousErrors()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
        });
        source.SetErrors("stable error");
        var stable = expression.ValidationErrors![0];

        source.ThrowOnGetErrors = true;
        source.RaiseErrorsChanged();

        await Assert.That(stable).IsNotNull();
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(expression.ValidationErrors![0]).IsSameReferenceAs(stable);
        await Assert.That(Validation.GetErrors(target)).Contains(stable!);
    }

    /// <summary>Verifies a faulty synchronous data-error indexer does not abort binding transfer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ThrowingDataErrorIndexerIsIgnored()
    {
        var source = new ThrowingDataErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingDataErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            ValidatesOnDataErrors = true,
        });

        await Assert.That(target.Text).IsEqualTo(ReadyValue);
        await Assert.That(expression.HasValidationError).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies a long-lived notification source does not retain an abandoned target.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifySubscriptionDoesNotRetainAbandonedTarget()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var targetReference = CreateAbandonedTarget(source);

        CollectGarbage(targetReference);
        var targetIsAlive = targetReference.TryGetTarget(out _);

        await Assert.That(targetIsAlive).IsFalse();
        await Assert.That(source.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Verifies replacing a notification value releases the retired provider while the binding remains alive.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifySubscriptionDoesNotRetainReplacedProvider()
    {
        var source = new NotifyValueHolder();
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(NotifyValueHolder.Child))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        var retiredReference = ReplaceNotifyValue(source);

        CollectGarbage(retiredReference);
        var retiredIsAlive = retiredReference.TryGetTarget(out _);

        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(target.Content).IsSameReferenceAs(source.Child);
        await Assert.That(retiredIsAlive).IsFalse();
        await Assert.That(source.Child.SubscriberCount).IsEqualTo(1);
    }

    /// <summary>Replaces a bound notification value and returns only a weak reference to the retired provider.</summary>
    /// <param name="source">The value-owning source.</param>
    /// <returns>The retired provider reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<NotifyErrorModel> ReplaceNotifyValue(NotifyValueHolder source)
    {
        var retired = source.Child;
        source.Child = new() { Value = "replacement" };
        return new(retired);
    }

    /// <summary>Reports distinct property and entity errors while returning itself as the bound value.</summary>
    private sealed class SelfNotifyErrorModel : INotifyDataErrorInfo
    {
        /// <summary>The property-level error.</summary>
        private string? _propertyError;

        /// <summary>The entity-level error.</summary>
        private string? _entityError;

        /// <summary>The explicitly managed notification handlers.</summary>
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged
        {
            add
            {
                _errorsChanged += value;
                SubscriberCount++;
            }

            remove
            {
                _errorsChanged -= value;
                SubscriberCount--;
            }
        }

        /// <inheritdoc/>
        public bool HasErrors => _propertyError is not null || _entityError is not null;

        /// <summary>Gets the self-referential bound value.</summary>
        public SelfNotifyErrorModel Self => this;

        /// <summary>Gets the number of active event subscriptions.</summary>
        internal int SubscriberCount { get; private set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName)
        {
            var error = string.IsNullOrEmpty(propertyName) ? _entityError : _propertyError;
            return error is null ? Array.Empty<string>() : new[] { error };
        }

        /// <summary>Replaces both error roles and raises one refresh notification.</summary>
        /// <param name="propertyError">The error associated with <see cref="Self"/>.</param>
        /// <param name="entityError">The provider's entity-level error.</param>
        internal void SetErrors(string? propertyError, string? entityError)
        {
            _propertyError = propertyError;
            _entityError = entityError;
            _errorsChanged?.Invoke(this, new(nameof(Self)));
        }
    }

    /// <summary>Invokes a newly registered handler before storing it, allowing a callback to replace this provider.</summary>
    private sealed class ReentrantRegistrationNotifyModel : INotifyDataErrorInfo
    {
        /// <summary>The reported entity error.</summary>
        private readonly string _error;

        /// <summary>The explicitly managed notification handlers.</summary>
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;

        /// <summary>Initializes a new instance of the <see cref="ReentrantRegistrationNotifyModel"/> class.</summary>
        /// <param name="error">The entity error to report.</param>
        internal ReentrantRegistrationNotifyModel(string error) => _error = error;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged
        {
            add
            {
                var callback = BeforeStore;
                BeforeStore = null;
                callback?.Invoke();
                value?.Invoke(this, new(string.Empty));
                _errorsChanged += value;
                SubscriberCount++;
            }

            remove
            {
                _errorsChanged -= value;
                SubscriberCount--;
            }
        }

        /// <inheritdoc/>
        public bool HasErrors => true;

        /// <summary>Gets or sets a callback invoked before the add accessor stores its handler.</summary>
        internal Action? BeforeStore { get; set; }

        /// <summary>Gets the number of active event subscriptions.</summary>
        internal int SubscriberCount { get; private set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName) => new[] { _error };
    }

    /// <summary>Owns a replaceable notification provider for registration reentrancy checks.</summary>
    private sealed class ReentrantNotifyValueHolder : INotifyPropertyChanged
    {
        /// <summary>The current provider.</summary>
        private ReentrantRegistrationNotifyModel _value;

        /// <summary>Initializes a new instance of the <see cref="ReentrantNotifyValueHolder"/> class.</summary>
        /// <param name="value">The initial provider.</param>
        internal ReentrantNotifyValueHolder(ReentrantRegistrationNotifyModel value) => _value = value;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the current provider.</summary>
        public ReentrantRegistrationNotifyModel Value
        {
            get => _value;
            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }
}
