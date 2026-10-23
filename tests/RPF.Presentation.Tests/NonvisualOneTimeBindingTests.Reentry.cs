// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises real ownership replacement across application callbacks.</summary>
public sealed partial class NonvisualOneTimeBindingTests
{
    /// <summary>A plain accepted source-callback write retires the pending expression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceGetterPlainWriteWinsOverOlderTransfer()
    {
        var target = new DependencyObject();
        var source = new ValueSource { Reading = () => target.SetValue(PlainProperty, PlainValue) };
        var older = BindingOperations.SetBinding(target, PlainProperty, Define(source));
        var value = target.GetValue(PlainProperty);
        var raw = target.ReadLocalValue(PlainProperty);
        var expression = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        var retired = Capture(older.UpdateTarget);
        await Assert.That(value).IsEqualTo(PlainValue);
        await Assert.That(raw).IsEqualTo(PlainValue);
        await Assert.That(expression).IsNull();
        await Assert.That(retired).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A nested converter replacement remains authoritative after the older conversion returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterReplacementCannotBeOverwritten()
    {
        var target = new DependencyObject();
        BindingExpressionBase? newer = null;
        var converter = new CallbackConverter(_ =>
        {
            newer = BindingOperations.SetBinding(target, PlainProperty, Define(new() { Value = ReplacementValue }));
            return PlainValue;
        });
        var older = BindingOperations.SetBinding(target, PlainProperty, Define(new(), converter));
        var value = target.GetValue(PlainProperty);
        var raw = target.ReadLocalValue(PlainProperty);
        var retired = Capture(older.UpdateTarget);
        BindingOperations.ClearBinding(target, PlainProperty);
        await Assert.That(value).IsEqualTo(ReplacementValue);
        await Assert.That(raw).IsSameReferenceAs(newer);
        await Assert.That(retired).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A failed initial conversion removes the pending origin without restoring its retired predecessor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialFailureDoesNotPreserveProvisionalWinner()
    {
        var target = new ProjectionTarget();
        target.SetValue(ProjectionTarget.Property, PreviousValue);
        var original = new InvalidOperationException("initial-converter-sentinel");
        var error = Capture(() => BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new(), new CallbackConverter(_ => throw original))));
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var owner = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        await Assert.That(error).IsSameReferenceAs(original);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(value).IsEqualTo(1);
        await Assert.That(owner).IsNull();
    }

    /// <summary>A failed new admission cannot restore an already retired accepted binding or its base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialFailureRetiresAcceptedPredecessorWithoutRestoringItsBase()
    {
        var target = new ProjectionTarget();
        var previousSource = new ValueSource();
        var previous = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(previousSource));
        var accepted = target.GetValue(ProjectionTarget.Property);
        var original = new InvalidOperationException("replacement-initial-sentinel");
        var error = Capture(() => BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new() { Value = ReplacementValue }, new CallbackConverter(_ => throw original))));
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var owner = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        var retired = Capture(previous.UpdateTarget);
        previous.Dispose();
        var afterRepeatedRetirement = target.GetValue(ProjectionTarget.Property);
        await Assert.That(accepted).IsEqualTo(InitialEffectiveValue);
        await Assert.That(error).IsSameReferenceAs(original);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(value).IsEqualTo(1);
        await Assert.That(owner).IsNull();
        await Assert.That(retired).IsTypeOf<InvalidOperationException>();
        await Assert.That(afterRepeatedRetirement).IsEqualTo(1);
        await Assert.That(previousSource.Reads).IsEqualTo(1);
    }

    /// <summary>A changing fallback prepares a raw winner without replacing the pending cached effective value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DynamicFallbackCapturesPreparedRawWithoutDoubleCoercion()
    {
        var target = new ProjectionTarget { FallbackValue = PreviousValue };
        target.CoerceValue(ProjectionTarget.Property);
        var initial = target.GetValue(ProjectionTarget.Property);
        target.FallbackValue = NextFallbackValue;
        var fallbackBefore = target.FallbackReads;
        object? pending = null;
        var source = new ValueSource { Reading = () => pending = target.GetValue(ProjectionTarget.Property) };
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source, new CallbackConverter(static _ => Binding.DoNothing)));
        var preparedReads = target.FallbackReads - fallbackBefore;
        var before = target.CoerceCalls;
        var fallbackPrepared = target.FallbackReads;
        target.CoerceValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var calls = target.CoerceCalls - before;
        var input = target.LastCoerceInput;
        var forceFallbackReads = target.FallbackReads - fallbackPrepared;
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(initial).IsEqualTo(PreviousEffectiveValue);
        await Assert.That(pending).IsEqualTo(PreviousEffectiveValue);
        await Assert.That(preparedReads).IsEqualTo(1);
        await Assert.That(value).IsEqualTo(NextFallbackEffectiveValue);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(input).IsEqualTo(NextFallbackValue);
        await Assert.That(forceFallbackReads).IsEqualTo(0);
        await Assert.That(raw).IsSameReferenceAs(expression);
    }

    /// <summary>An error after a real raw/effective acceptance preserves the accepted scalar.</summary>
    /// <param name="replace">Whether the metadata callback installs an even newer expression first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PostWriteErrorPreservesAcceptedPrefixAndNewerOwner(bool replace)
    {
        var target = new ProjectionTarget();
        var original = new InvalidOperationException("post-write-sentinel");
        BindingExpressionBase? newer = null;
        target.Changed = _ =>
        {
            target.Changed = null;
            if (replace)
            {
                newer = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new() { Value = ReplacementValue }));
            }

            throw original;
        };
        var error = Capture(() => BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new())));
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var queried = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(error).IsSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(replace ? ReplacementEffectiveValue : InitialEffectiveValue);
        if (replace)
        {
            await Assert.That(raw).IsSameReferenceAs(newer);
            await Assert.That(queried).IsSameReferenceAs(newer);
        }
        else
        {
            await Assert.That(raw).IsEqualTo(SourceValue);
            await Assert.That(queried).IsNull();
        }
    }

    /// <summary>A later explicit refresh failure leaves the healthy installed expression and accepted base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UpdateTargetFailureKeepsInstalledOwner()
    {
        var target = new DependencyObject();
        var source = new ValueSource();
        var original = new InvalidOperationException("later-converter-sentinel");
        var throwing = false;
        var expression = BindingOperations.SetBinding(target, PlainProperty, Define(source, new CallbackConverter(value => throwing ? throw original : value)));
        source.Value = ReplacementValue;
        throwing = true;
        var error = Capture(expression.UpdateTarget);
        var raw = target.ReadLocalValue(PlainProperty);
        var value = target.GetValue(PlainProperty);
        var queried = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        BindingOperations.ClearBinding(target, PlainProperty);
        await Assert.That(error).IsSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(SourceValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(queried).IsSameReferenceAs(expression);
    }

    /// <summary>A failed ordinary-write getter cannot detach the actual expression before raw acceptance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedOrdinaryWriteKeepsBinding()
    {
        var target = new ProjectionTarget();
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new()));
        var original = new InvalidOperationException("plain-write-getter-sentinel");
        target.ReadFailure = original;
        var error = Capture(() => target.SetValue(ProjectionTarget.Property, PlainValue));
        target.ReadFailure = null;
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var queried = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(error).IsSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(InitialEffectiveValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(queried).IsSameReferenceAs(expression);
    }

    /// <summary>The RPF disposal extension preserves only an accepted scalar, while normal clear removes its source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeAndClearHaveDistinctLocalDispositions()
    {
        var target = new ProjectionTarget();
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new()));
        expression.Dispose();
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var queried = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        var afterNoBindingClear = target.ReadLocalValue(ProjectionTarget.Property);
        target.ClearValue(ProjectionTarget.Property);
        var empty = target.ReadLocalValue(ProjectionTarget.Property);
        await Assert.That(raw).IsEqualTo(SourceValue);
        await Assert.That(value).IsEqualTo(InitialEffectiveValue);
        await Assert.That(queried).IsNull();
        await Assert.That(afterNoBindingClear).IsEqualTo(SourceValue);
        await Assert.That(empty).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Accepted ABA target mutations during preparation cannot revive an older admission.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparationAbaMutationCancelsOlderAdmission()
    {
        var target = new ProjectionTarget();
        var boxed = (object)PreviousValue;
        target.SetValue(ProjectionTarget.Property, boxed);
        target.BeforeRead = () =>
        {
            target.ClearValue(ProjectionTarget.Property);
            target.SetValue(ProjectionTarget.Property, boxed);
        };
        var source = new ValueSource();
        var canceled = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source));
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        var retired = Capture(canceled.UpdateTarget);
        await Assert.That(raw).IsSameReferenceAs(boxed);
        await Assert.That(value).IsEqualTo(PreviousEffectiveValue);
        await Assert.That(source.Reads).IsEqualTo(0);
        await Assert.That(retired).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Fallback reentry is a real callout and cannot be exempted as admission-owned initialization.</summary>
    /// <param name="throwAfterReplacement">Whether fallback throws after accepting its nested owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FallbackReplacementWinsDuringMissingStoreInitialization(bool throwAfterReplacement)
    {
        var target = new ProjectionTarget();
        BindingExpressionBase? newer = null;
        var original = new InvalidOperationException("fallback-sentinel");
        target.BeforeFallback = () =>
        {
            newer = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new() { Value = ReplacementValue }));
            if (!throwAfterReplacement)
            {
                return;
            }

            throw original;
        };
        var source = new ValueSource();
        var error = Capture(() => BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source)));
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(error).IsSameReferenceAs(throwAfterReplacement ? original : null);
        await Assert.That(source.Reads).IsEqualTo(0);
        await Assert.That(raw).IsSameReferenceAs(newer);
        await Assert.That(value).IsEqualTo(ReplacementEffectiveValue);
    }

    /// <summary>Mutable definitions cannot switch the admitted nonvisual source/mode/path after a callout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdmissionCapturesSelectorsBeforeMutationCallbacks()
    {
        var target = new ProjectionTarget();
        var selected = new ValueSource();
        var unselected = new ValueSource { Value = ReplacementValue };
        var binding = Define(selected);
        var failures = new List<Exception?>();
        target.BeforeMutation = () =>
        {
            failures.Add(Capture(() => binding.Source = unselected));
            failures.Add(Capture(() => binding.Mode = BindingMode.TwoWay));
            failures.Add(Capture(() => binding.Path = new("Missing")));
            failures.Add(Capture(() => binding.RelativeSource = RelativeSource.Self));
            failures.Add(Capture(() => binding.ElementName = "other"));
        };
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, binding);
        var value = target.GetValue(ProjectionTarget.Property);
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(value).IsEqualTo(InitialEffectiveValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(selected.Reads).IsEqualTo(1);
        await Assert.That(selected.Adds).IsEqualTo(0);
        await Assert.That(unselected.Reads).IsEqualTo(0);
        await Assert.That(unselected.Adds).IsEqualTo(0);
    }

    /// <summary>A binding-specific clear or disposal cannot retire a replacement accepted by its mutation guard.</summary>
    /// <param name="dispose">Whether the RPF disposal extension triggers the guard.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetirementGuardReplacementRemainsAuthoritative(bool dispose)
    {
        var target = new ProjectionTarget();
        var older = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new()));
        BindingExpressionBase? newer = null;
        target.BeforeMutation = () => newer = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(new() { Value = ReplacementValue }));
        if (dispose)
        {
            older.Dispose();
        }
        else
        {
            BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        }

        var value = target.GetValue(ProjectionTarget.Property);
        var raw = target.ReadLocalValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(value).IsEqualTo(ReplacementEffectiveValue);
        await Assert.That(raw).IsSameReferenceAs(newer);
    }
}
