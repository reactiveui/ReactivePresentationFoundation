// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual nonvisual local expressions through canonical public operations.</summary>
[NotInParallel]
public sealed partial class NonvisualOneTimeBindingTests
{
    /// <summary>Transfers, explicitly refreshes and retires an actual raw local expression.</summary>
    /// <param name="content">Whether the receiving object is a content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LocalIdentityEnumerationRefreshAndClear(bool content)
    {
        DependencyObject target = content ? new FrameworkContentElement() : new DependencyObject();
        var source = new ValueSource();
        var definition = Define(source);
        var expression = BindingOperations.SetBinding(target, PlainProperty, definition);
        var initial = target.GetValue(PlainProperty);
        var raw = target.ReadLocalValue(PlainProperty);
        var queried = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        var local = target.GetLocalValueEnumerator();
        var found = 0;
        while (local.MoveNext())
        {
            if (ReferenceEquals(local.Current.Property, PlainProperty) && ReferenceEquals(local.Current.Value, expression))
            {
                found++;
            }
        }

        source.Value = ReplacementValue;
        source.Raise();
        var ignored = target.GetValue(PlainProperty);
        expression.UpdateTarget();
        var updated = target.GetValue(PlainProperty);
        target.SetCurrentValue(PlainProperty, PlainValue);
        var currentRaw = target.ReadLocalValue(PlainProperty);
        var currentExpression = target.GetLocalExpression(PlainProperty);
        var current = target.GetValue(PlainProperty);
        var definitionIdentity = BindingOperations.GetBindingBase(target, PlainProperty);
        BindingOperations.ClearBinding(target, PlainProperty);
        var cleared = target.GetValue(PlainProperty);
        var empty = target.ReadLocalValue(PlainProperty);
        var detached = Capture(expression.UpdateTarget);
        await Assert.That(initial).IsEqualTo(SourceValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(queried).IsSameReferenceAs(expression);
        await Assert.That(found).IsEqualTo(1);
        await Assert.That(ignored).IsEqualTo(SourceValue);
        await Assert.That(updated).IsEqualTo(ReplacementValue);
        await Assert.That(currentRaw).IsEqualTo(PlainValue);
        await Assert.That(currentExpression).IsSameReferenceAs(expression);
        await Assert.That(current).IsEqualTo(PlainValue);
        await Assert.That(definitionIdentity).IsSameReferenceAs(definition);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(empty).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(detached).IsTypeOf<InvalidOperationException>();
        await Assert.That(source.Adds).IsEqualTo(0);
        await Assert.That(source.Removes).IsEqualTo(0);
    }

    /// <summary>Clears an owned nonvisual expression even when current projection hides it from public local enumeration.</summary>
    /// <param name="content">Whether the receiving object is a content element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAllBindingsRetiresExpressionUnderCurrentProjection(bool content)
    {
        DependencyObject target = content ? new FrameworkContentElement() : new DependencyObject();
        var expression = BindingOperations.SetBinding(target, PlainProperty, Define(new()));
        target.SetCurrentValue(PlainProperty, PlainValue);
        await Assert.That(target.ReadLocalValue(PlainProperty)).IsEqualTo(PlainValue);
        await Assert.That(target.GetLocalExpression(PlainProperty)).IsSameReferenceAs(expression);

        BindingOperations.ClearAllBindings(target);

        await Assert.That(target.GetLocalExpression(PlainProperty)).IsNull();
        await Assert.That(target.ReadLocalValue(PlainProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(target.GetValue(PlainProperty)).IsEqualTo(0);
        await Assert.That(Capture(expression.UpdateTarget)).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A newly installed DoNothing expression exposes the default before coercing it once.</summary>
    /// <param name="invalidate">Whether to force through InvalidateProperty.</param>
    /// <param name="priorCurrent">Whether the replaced local value has an earlier current assignment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task PendingDoNothingUsesDefaultAndInvokesCoercion(bool invalidate, bool priorCurrent)
    {
        var target = new ProjectionTarget();
        target.SetValue(ProjectionTarget.Property, PreviousValue);
        if (priorCurrent)
        {
            target.SetCurrentValue(ProjectionTarget.Property, PreviousCurrentValue);
        }

        var observedPending = false;
        var source = new ValueSource
        {
            Reading = () => observedPending = Equals(target.GetValue(ProjectionTarget.Property), 0) &&
                target.ReadLocalValue(ProjectionTarget.Property) is BindingExpression,
        };
        var initialCalls = target.CoerceCalls;
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source, new CallbackConverter(static _ => Binding.DoNothing)));
        var installedValue = target.GetValue(ProjectionTarget.Property);
        var installationCalls = target.CoerceCalls - initialCalls;
        var before = target.CoerceCalls;
        if (invalidate)
        {
            target.InvalidateProperty(ProjectionTarget.Property);
        }
        else
        {
            target.CoerceValue(ProjectionTarget.Property);
        }

        var calls = target.CoerceCalls - before;
        var input = target.LastCoerceInput;
        var value = target.GetValue(ProjectionTarget.Property);
        var retained = target.ReadLocalValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        await Assert.That(observedPending).IsTrue();
        await Assert.That(installedValue).IsEqualTo(1);
        await Assert.That(installationCalls).IsEqualTo(1);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(input).IsEqualTo(0);
        await Assert.That(value).IsEqualTo(1);
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>A lower write cannot reinterpret a previous final value as a raw base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingLowerWriteAndNewerCurrentKeepUncoercedInputs()
    {
        var target = new ProjectionTarget();
        target.SetValue(ProjectionTarget.Property, PreviousValue);
        var afterLower = 0;
        var afterCurrent = 0;
        var source = new ValueSource
        {
            Reading = () =>
            {
                target.WriteStyle(NextFallbackEffectiveValue);
                afterLower = (int)target.GetValue(ProjectionTarget.Property);
                target.SetCurrentValue(ProjectionTarget.Property, NewCurrentValue);
                afterCurrent = (int)target.GetValue(ProjectionTarget.Property);
            },
        };
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source, new CallbackConverter(static _ => Binding.DoNothing)));
        var installed = BindingOperations.GetBindingExpressionBase(target, ProjectionTarget.Property);
        var value = target.GetValue(ProjectionTarget.Property);
        BindingOperations.ClearBinding(target, ProjectionTarget.Property);
        var lower = target.GetValue(ProjectionTarget.Property);
        await Assert.That(afterLower).IsEqualTo(1);
        await Assert.That(afterCurrent).IsEqualTo(NewCurrentEffectiveValue);
        await Assert.That(value).IsEqualTo(1);
        await Assert.That(installed).IsSameReferenceAs(expression);
        await Assert.That(lower).IsEqualTo(LowerEffectiveValue);
    }

    /// <summary>Unsupported directions preserve an existing real expression and never touch the attempted source.</summary>
    /// <param name="mode">The deferred source mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(BindingMode.TwoWay)]
    [Arguments(BindingMode.OneWayToSource)]
    public async Task UnsupportedDirectionsRejectBeforeReplacingOwner(BindingMode mode)
    {
        var target = new DependencyObject();
        var original = BindingOperations.SetBinding(target, PlainProperty, Define(new()));
        var attempted = new ValueSource();
        var definition = Define(attempted);
        definition.Mode = mode;
        var error = Capture(() => BindingOperations.SetBinding(target, PlainProperty, definition));
        var retained = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        BindingOperations.ClearBinding(target, PlainProperty);
        await Assert.That(error).IsTypeOf<NotSupportedException>();
        await Assert.That(retained).IsSameReferenceAs(original);
        await Assert.That(attempted.Reads).IsEqualTo(0);
        await Assert.That(attempted.Adds).IsEqualTo(0);
    }

    /// <summary>Mutable Freezable targets accept snapshots while frozen targets reject before source-side effects.</summary>
    /// <param name="animation">Whether the target also has animation semantics.</param>
    /// <param name="frozen">Whether the target is immutable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FreezableTargetsAcceptSnapshotsUntilFrozen(bool animation, bool frozen)
    {
        Freezable target = animation ? new AnimationTarget() : new FreezableTarget();
        if (frozen)
        {
            target.Freeze();
        }

        var source = new ValueSource();
        var error = Capture(() => BindingOperations.SetBinding(target, PlainProperty, Define(source)));
        var value = target.GetValue(PlainProperty);
        var binding = BindingOperations.GetBindingBase(target, PlainProperty);
        if (frozen)
        {
            await Assert.That(error).IsTypeOf<InvalidOperationException>();
            await Assert.That(value).IsEqualTo(0);
            await Assert.That(binding).IsNull();
            await Assert.That(source.Reads).IsEqualTo(0);
        }
        else
        {
            await Assert.That(error).IsNull();
            await Assert.That(value).IsEqualTo(SourceValue);
            await Assert.That(binding).IsNotNull();
            await Assert.That(source.Reads).IsEqualTo(1);
            BindingOperations.ClearBinding(target, PlainProperty);
        }

        await Assert.That(source.Adds).IsEqualTo(0);
    }

    /// <summary>Other selectors cannot silently introduce an unsupported nonvisual context route.</summary>
    /// <param name="named">Whether the conflicting selector is an element name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContextSelectorsRejectBeforeSourceReading(bool named)
    {
        var source = new ValueSource();
        var binding = Define(source);
        if (named)
        {
            binding.ElementName = "unsupported";
        }
        else
        {
            binding.RelativeSource = RelativeSource.Self;
        }

        var error = Capture(() => BindingOperations.SetBinding(new FrameworkContentElement(), PlainProperty, binding));
        await Assert.That(error).IsTypeOf<NotSupportedException>();
        await Assert.That(source.Reads).IsEqualTo(0);
    }

    /// <summary>A real document run keeps its fixed source across parent removal and updates its text wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentRunUsesItsCanonicalTextPropertyWithoutContextFallback()
    {
        var parent = new System.Windows.Documents.Span();
        var run = new System.Windows.Documents.Run();
        parent.Inlines.Add(run);
        var source = new ValueSource();
        var definition = Define(source);
        definition.StringFormat = "value:{0}";
        var expression = BindingOperations.SetBinding(run, System.Windows.Documents.Run.TextProperty, definition);
        var initial = run.Text;
        source.Value = ReplacementValue;
        source.Raise();
        var ignored = run.Text;
        expression.UpdateTarget();
        var updated = run.Text;
        _ = parent.Inlines.Remove(run);
        source.Value = PlainValue;
        expression.UpdateTarget();
        var detached = run.Text;
        var local = run.ReadLocalValue(System.Windows.Documents.Run.TextProperty);
        BindingOperations.ClearBinding(run, System.Windows.Documents.Run.TextProperty);
        var empty = run.Text;
        await Assert.That(initial).IsEqualTo("value:7");
        await Assert.That(ignored).IsEqualTo("value:7");
        await Assert.That(updated).IsEqualTo("value:19");
        await Assert.That(detached).IsEqualTo("value:23");
        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(empty).IsEqualTo(string.Empty);
        await Assert.That(source.Adds).IsEqualTo(0);
    }
}
