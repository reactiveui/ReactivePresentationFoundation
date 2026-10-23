// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real priority child expressions, selection and owned producer lifetimes.</summary>
public sealed partial class PriorityBindingExpressionTests
{
    /// <summary>The FirstValue test value.</summary>
    private const string FirstValue = "first";

    /// <summary>The SecondValue test value.</summary>
    private const string SecondValue = "second";

    /// <summary>The ParentFallback test value.</summary>
    private const string ParentFallback = "parent fallback";

    /// <summary>The RecoveredValue test value.</summary>
    private const string RecoveredValue = "recovered";

    /// <summary>The EditedSecondValue test value.</summary>
    private const string EditedSecondValue = "edited second";

    /// <summary>The ReplacementValue test value.</summary>
    private const string ReplacementValue = "replacement";

    /// <summary>The SourceOnlyEdit test value.</summary>
    private const string SourceOnlyEdit = "source-only edit";

    /// <summary>The NumericSourceValue test value.</summary>
    private const double NumericSourceValue = 12.5;

    /// <summary>Checks new public reference properties preserve the canonical oblivious metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicReferencePropertiesPreserveCanonicalNullabilityMetadata()
    {
        var context = new NullabilityInfoContext();
        var type = typeof(PriorityBindingExpression);
        await Assert.That(context.Create(type.GetProperty(nameof(PriorityBindingExpression.ParentPriorityBinding))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetProperty(nameof(PriorityBindingExpression.BindingExpressions))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetProperty(nameof(PriorityBindingExpression.ActiveBindingExpression))!).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks failure recovery and verifies both public APIs return the actual selected child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstLegalChildRecoversAndKeepsItsExpressionIdentity()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        var binding = Priority(Child(first), Child(second));
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        var lower = expression.ActiveBindingExpression;
        var initial = target.Text;
        first.Value = FirstValue;
        var higher = expression.ActiveBindingExpression;
        var recovered = target.Text;
        first.Value = DependencyProperty.UnsetValue;
        await Assert.That(initial).IsEqualTo(SecondValue);
        await Assert.That(recovered).IsEqualTo(FirstValue);
        await Assert.That(higher).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(lower).IsSameReferenceAs(expression.BindingExpressions[1]);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(lower);
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)).IsSameReferenceAs(lower);
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsSameReferenceAs(lower);
        await Assert.That(BindingOperations.GetPriorityBindingExpression(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
        await Assert.That(BindingOperations.GetPriorityBinding(target, TextBlock.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)).IsNull();
    }

    /// <summary>Checks lower producers stay dormant while earlier failed children remain attentive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DormantChildrenAcquireAndReleaseRealProducerSubscriptions()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var last = new Producer("last");
        var target = new TextBlock();
        var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(first), Child(second), Child(last)));
        var firstListeners = first.ListenerCount;
        var secondListeners = second.ListenerCount;
        var lastListeners = last.ListenerCount;
        first.Value = FirstValue;
        var dormantSecond = second.ListenerCount;
        second.Value = "new second";
        var whileDormant = target.Text;
        first.Value = DependencyProperty.UnsetValue;
        var restored = target.Text;
        expression.Dispose();
        await Assert.That(firstListeners).IsEqualTo(1);
        await Assert.That(secondListeners).IsEqualTo(1);
        await Assert.That(lastListeners).IsEqualTo(0);
        await Assert.That(dormantSecond).IsEqualTo(0);
        await Assert.That(whileDormant).IsEqualTo(FirstValue);
        await Assert.That(restored).IsEqualTo("new second");
        await Assert.That(first.ListenerCount + second.ListenerCount + last.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks child fallback is a winning value while the parent fallback waits for every child failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildFallbackWinsBeforeLaterSourceAndParentFallback()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var child = Child(first);
        child.FallbackValue = "child fallback";
        var binding = Priority(child, Child(second));
        binding.FallbackValue = ParentFallback;
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        await Assert.That(target.Text).IsEqualTo("child fallback");
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks every failed child leaves selection empty and only then applies the parent's fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllFailuresUseParentFallbackAndRemainRecoverable()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(DependencyProperty.UnsetValue);
        var binding = Priority(Child(first), Child(second));
        binding.FallbackValue = ParentFallback;
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        var initial = target.Text;
        var initialActive = expression.ActiveBindingExpression;
        second.Value = RecoveredValue;
        await Assert.That(initial).IsEqualTo(ParentFallback);
        await Assert.That(initialActive).IsNull();
        await Assert.That(target.Text).IsEqualTo(RecoveredValue);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[1]);
    }

    /// <summary>Checks a null source value succeeds and inherits the parent's null replacement and format.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullSuccessInheritsParentPoliciesAndLeavesLowerChildDormant()
    {
        var first = new Producer(null);
        var second = new Producer(SecondValue);
        var binding = Priority(Child(first), Child(second));
        binding.TargetNullValue = "nothing";
        binding.StringFormat = "parent {0}";
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        await Assert.That(target.Text).IsEqualTo("nothing");
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks explicitly supplied child policies take precedence over parent policies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildNullAndFormatPoliciesOverrideParentPolicies()
    {
        var first = new Producer(null);
        var child = Child(first);
        child.TargetNullValue = "child null";
        child.StringFormat = "child {0}";
        var binding = Priority(child);
        binding.TargetNullValue = "parent null";
        binding.StringFormat = "parent {0}";
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, binding);
        await Assert.That(target.Text).IsEqualTo("child null");
    }

    /// <summary>Checks DoNothing retains the selected child's last value and does not activate a lower source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoNothingRetainsThePriorValueAndActiveChild()
    {
        var first = new Producer(FirstValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(first), Child(second)));
        var active = expression.ActiveBindingExpression;
        first.Value = Binding.DoNothing;
        await Assert.That(target.Text).IsEqualTo(FirstValue);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(active);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks a target assignment keeps a priority expression that has no active child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TargetEditWithoutAnActiveChildPreservesTheRecoverableParent()
    {
        var source = new Producer(DependencyProperty.UnsetValue);
        var binding = Priority(Child(source));
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, binding);
        target.Text = "target edit";
        var retained = BindingOperations.GetPriorityBindingExpression(target, TextBlock.TextProperty);
        source.Value = RecoveredValue;
        await Assert.That(retained).IsSameReferenceAs(expression);
        await Assert.That(target.Text).IsEqualTo(RecoveredValue);
    }

    /// <summary>Checks active TwoWay children own pending edits and explicit source updates after selection changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActiveTwoWayChildOwnsDirtyStateAndExplicitSourceUpdates()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(EditableChild(first), EditableChild(second)));
        target.Text = EditedSecondValue;
        var dirtyParent = expression.IsDirty;
        var dirtyChild = expression.ActiveBindingExpression!.IsDirty;
        var beforeUpdate = second.Value;
        expression.UpdateSource();
        var afterUpdate = second.Value;
        first.Value = FirstValue;
        target.Text = "edited first";
        expression.UpdateSource();
        await Assert.That(dirtyParent).IsTrue();
        await Assert.That(dirtyChild).IsTrue();
        await Assert.That(beforeUpdate).IsEqualTo(SecondValue);
        await Assert.That(afterUpdate).IsEqualTo(EditedSecondValue);
        await Assert.That(first.Value).IsEqualTo("edited first");
        await Assert.That(second.Value).IsEqualTo(EditedSecondValue);
        await Assert.That(expression.IsDirty).IsFalse();
    }

    /// <summary>Checks selecting a OneWay child changes target-assignment behavior to ordinary binding replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActiveOneWayChildMakesTargetAssignmentReplaceTheParent()
    {
        var first = new Producer(FirstValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(Child(first), EditableChild(second)));
        target.Text = ReplacementValue;
        first.Value = "later source";
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(target.Text).IsEqualTo(ReplacementValue);
        await Assert.That(first.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks OneTime children reacquire their source when a higher priority child later fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneTimeChildReactivatesAfterDormancy()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var lower = Child(second);
        lower.Mode = BindingMode.OneTime;
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(Child(first), lower));
        second.Value = "ignored while active";
        var oneTime = target.Text;
        first.Value = FirstValue;
        second.Value = "fresh activation";
        first.Value = DependencyProperty.UnsetValue;
        await Assert.That(oneTime).IsEqualTo(SecondValue);
        await Assert.That(target.Text).IsEqualTo("fresh activation");
    }

    /// <summary>Checks the active child joins a named group inherited from the priority definition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedGroupCoordinatesOnlyTheActiveRealChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var group = new BindingGroup { Name = "edit" };
        var target = new TextBlock { BindingGroup = group };
        var binding = Priority(EditableChild(first), EditableChild(second));
        binding.BindingGroupName = "edit";
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        var lower = expression.ActiveBindingExpression;
        var lowerGroup = lower!.BindingGroup;
        first.Value = FirstValue;
        var upper = expression.ActiveBindingExpression;
        target.Text = "group edit";
        var success = group.UpdateSources();
        await Assert.That(lowerGroup).IsSameReferenceAs(group);
        await Assert.That(lower.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(upper!.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions).HasSingleItem();
        await Assert.That(group.BindingExpressions[0]).IsSameReferenceAs(expression);
        await Assert.That(success).IsTrue();
        await Assert.That(first.Value).IsEqualTo("group edit");
    }

    /// <summary>Checks validation belongs to the selected child and disappears when that child becomes dormant.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentValidationErrorFollowsOnlyTheSelectedChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var lower = EditableChild(second);
        lower.ValidationRules.Add(new RejectRule());
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(first), lower));
        target.Text = "rejected";
        expression.UpdateSource();
        var invalid = expression.HasValidationError;
        var targetInvalid = Validation.GetHasError(target);
        first.Value = FirstValue;
        await Assert.That(invalid).IsTrue();
        await Assert.That(targetInvalid).IsTrue();
        await Assert.That(expression.HasValidationError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Checks source registration can replace the parent without orphaning the in-progress child observer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationReentryRetiresEveryRetainedChild()
    {
        var target = new TextBlock();
        var source = new Producer(FirstValue);
        var replacement = new TextBlock { Text = ReplacementValue };
        source.OnRegister = () => target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = replacement });
        using var retired = target.SetBinding(TextBlock.TextProperty, Priority(Child(source)));
        await Assert.That(target.Text).IsEqualTo(ReplacementValue);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)!.Source).IsSameReferenceAs(replacement);
    }

    /// <summary>Checks converter reentry cannot publish a stale priority value after a new binding takes ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterReplacementRetiresTheOldParentBeforePublication()
    {
        var target = new TextBlock();
        var source = new Producer("stale");
        var replacement = new TextBlock { Text = ReplacementValue };
        var child = Child(source);
        child.Converter = new CallbackConverter(() => target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = replacement }));
        using var retired = target.SetBinding(TextBlock.TextProperty, Priority(child));
        await Assert.That(target.Text).IsEqualTo(ReplacementValue);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks cleanup attempts every child after one real producer removal throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CleanupRetiresOtherChildrenAfterTheFirstProducerFailure()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, Priority(Child(first), Child(second)));
        first.ThrowOnRemove = true;
        await Assert.That(() => expression.Dispose()).Throws<InvalidOperationException>();
        await Assert.That(first.ListenerCount).IsEqualTo(0);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks empty priority expressions and detached parents follow the canonical no-active update no-op.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyAndDetachedParentsAcceptExplicitUpdatesWithoutAnActiveChild()
    {
        var target = new TextBlock();
        var binding = Priority();
        binding.FallbackValue = "empty";
        var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, binding);
        expression.UpdateSource();
        expression.UpdateTarget();
        var active = expression.ActiveBindingExpression;
        expression.Dispose();
        expression.UpdateSource();
        expression.UpdateTarget();
        await Assert.That(active).IsNull();
        await Assert.That(target.Text).IsEqualTo("empty");
    }

    /// <summary>Checks inherited formatting sees the numeric source before implicit string conversion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritedNumericFormatRunsBeforeDefaultStringConversion()
    {
        var source = new Producer(NumericSourceValue);
        var child = Child(source);
        child.ConverterCulture = CultureInfo.InvariantCulture;
        var binding = Priority(child);
        binding.StringFormat = "{0:F2}";
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, binding);
        await Assert.That(target.Text).IsEqualTo("12.50");
    }

    /// <summary>Checks initial DoNothing retains the applicable default without starting a lower producer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialDoNothingSelectsTheFirstChildAndRetainsTheDefault()
    {
        var first = new Producer(Binding.DoNothing);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(first), Child(second)));
        await Assert.That(target.Text).IsEqualTo(TextBlock.TextProperty.GetMetadata(typeof(TextBlock)).DefaultValue);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks the active child's PropertyChanged trigger writes ordinary target edits immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActivePropertyChangedTriggerWritesOnlyItsOwnSource()
    {
        var first = new Producer(FirstValue);
        var second = new Producer(SecondValue);
        var child = EditableChild(first);
        child.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(child, EditableChild(second)));
        target.Text = "immediate edit";
        await Assert.That(first.Value).IsEqualTo("immediate edit");
        await Assert.That(second.Value).IsEqualTo(SecondValue);
        await Assert.That(expression.IsDirty).IsFalse();
    }

    /// <summary>Checks shared focus observation uses the active child's target metadata default trigger.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActiveDefaultTextBoxTriggerCommitsOnLostFocus()
    {
        var source = new Producer(FirstValue);
        var child = EditableChild(source);
        child.UpdateSourceTrigger = UpdateSourceTrigger.Default;
        var target = new TextBox();
        var other = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, Priority(child));
        _ = target.Focus();
        target.Text = "focus edit";
        var beforeFocusLoss = source.Value;
        _ = other.Focus();
        await Assert.That(beforeFocusLoss).IsEqualTo(FirstValue);
        await Assert.That(source.Value).IsEqualTo("focus edit");
        _ = System.Windows.Input.Keyboard.Focus(null);
    }

    /// <summary>Checks source-only activation sends the existing target to the first eligible source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceOnlyChildUsesTheExistingTargetAndPreservesTargetEdits()
    {
        var source = new Producer("source");
        var child = EditableChild(source);
        child.Mode = BindingMode.OneWayToSource;
        var target = new TextBlock { Text = "existing target" };
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(child));
        var activated = source.Value;
        target.Text = SourceOnlyEdit;
        expression.UpdateSource();
        await Assert.That(activated).IsEqualTo("existing target");
        await Assert.That(source.Value).IsEqualTo(SourceOnlyEdit);
        await Assert.That(target.Text).IsEqualTo(SourceOnlyEdit);
    }

    /// <summary>Checks explicit parent UpdateTarget refreshes the selected child without rereading a failed higher source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UpdateTargetRefreshesOnlyTheActiveChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(first), Child(second)));
        first.SetSilently("silent higher recovery");
        second.SetSilently("silent lower edit");
        expression.UpdateTarget();
        await Assert.That(target.Text).IsEqualTo("silent lower edit");
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[1]);
    }

    /// <summary>Checks an effective target write from a converter survives the enclosing priority transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterCurrentTargetWriteSupersedesTheStaleEffectiveTransfer()
    {
        var source = new Producer("source");
        var target = new TextBlock();
        var child = Child(source);
        child.Converter = new CallbackConverter(() => target.SetCurrentValue(TextBlock.TextProperty, "callback target"));
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(child));
        await Assert.That(target.Text).IsEqualTo("callback target");
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
    }

    /// <summary>Checks a newer genuine source event during conversion supersedes the stale source snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterSourceReentrySettlesOnTheNewestProducerValue()
    {
        var source = new Producer("stale");
        var target = new TextBlock();
        var child = Child(source);
        var changed = false;
        child.Converter = new CallbackConverter(() =>
        {
            if (changed)
            {
                return;
            }

            changed = true;
            source.Value = "newest";
        });
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(child));
        await Assert.That(target.Text).IsEqualTo("newest");
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)).IsSameReferenceAs(((PriorityBindingExpression)expression).ActiveBindingExpression);
    }

    /// <summary>Creates an ordered priority definition.</summary>
    /// <param name="children">The ordered child definitions.</param>
    /// <returns>The configured definition.</returns>
    private static PriorityBinding Priority(params Binding[] children)
    {
        var binding = new PriorityBinding();
        foreach (var child in children)
        {
            binding.Bindings.Add(child);
        }

        return binding;
    }

    /// <summary>Creates a dynamically observed single-source child.</summary>
    /// <param name="source">The producer to observe.</param>
    /// <returns>The configured child.</returns>
    private static Binding Child(Producer source) => new(nameof(Producer.Value)) { Source = source, Mode = BindingMode.OneWay };

    /// <summary>Creates a child with deferred explicit source writes.</summary>
    /// <param name="source">The producer to edit.</param>
    /// <returns>The configured child.</returns>
    private static Binding EditableChild(Producer source) => new(nameof(Producer.Value)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };

    /// <summary>Provides real mutable values and exposes actual notification registrations.</summary>
    /// <param name="initialValue">The initial source value, including binding sentinels.</param>
    private sealed class Producer(object? initialValue) : INotifyPropertyChanged
    {
        /// <summary>Stores the mutable producer value.</summary>
        private object? _value = initialValue;

        /// <summary>Stores the real notification handlers.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _changed += value;
                OnRegister?.Invoke();
            }

            remove
            {
                _changed -= value;
                if (!ThrowOnRemove)
                {
                    return;
                }

                throw new InvalidOperationException("producer removal");
            }
        }

        /// <summary>Gets or sets the source value and raises a genuine producer notification.</summary>
        public object? Value
        {
            get => _value;
            set
            {
                _value = value;
                _changed?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Gets the current number of genuine registered source handlers.</summary>
        public int ListenerCount => _changed?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the callback run by the producer's registration accessor.</summary>
        public Action? OnRegister { get; set; }

        /// <summary>Gets or sets whether the real removal accessor throws after removing its handler.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Changes the source without notifying its observers.</summary>
        /// <param name="value">The silently assigned source value.</param>
        public void SetSilently(object? value) => _value = value;
    }

    /// <summary>Rejects a raw target proposal during the ordinary child validation pipeline.</summary>
    private sealed class RejectRule : ValidationRule
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => new(false, "rejected");
    }

    /// <summary>Invokes application replacement code during source conversion.</summary>
    /// <param name="callback">The callback replacing the parent binding.</param>
    private sealed class CallbackConverter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            callback();
            return value;
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
    }
}
