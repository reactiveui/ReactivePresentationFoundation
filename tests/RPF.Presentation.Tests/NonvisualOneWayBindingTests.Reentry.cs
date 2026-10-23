// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual producer callouts inside guarded source transfer and retirement.</summary>
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>A producer raising while registering cannot recurse into its source getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationNotificationSettlesLatestValue()
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        source.Adding = () => source.Number = ChangedValue;
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(value).IsEqualTo(ChangedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(source.Reads).IsEqualTo(TwoTransfers);
    }

    /// <summary>Replacing the pending owner inside an add accessor disposes the returned token once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddCallbackScalarWriteRetiresPendingToken()
    {
        var target = new DependencyObject();
        var source = new NotificationSource { Adding = () => target.SetValue(ValueProperty, NewOwnerValue) };
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        source.Number = LaterValue;
        var later = target.GetValue(ValueProperty);
        await Assert.That(value).IsEqualTo(NewOwnerValue);
        await Assert.That(raw).IsEqualTo(NewOwnerValue);
        await Assert.That(later).IsEqualTo(NewOwnerValue);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>A failing new registration never resurrects the genuinely subscribed old binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationFailureRetiresPredecessorAndPreservesOriginalError()
    {
        var target = new DependencyObject();
        var oldSource = new NotificationSource();
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(oldSource));
        var fault = new InvalidOperationException("original add failure");
        var source = new NotificationSource { Adding = () => throw fault };
        var error = Capture(() => BindingOperations.SetBinding(target, ValueProperty, Define(source)));
        var raw = target.ReadLocalValue(ValueProperty);
        oldSource.Number = LaterValue;
        var value = target.GetValue(ValueProperty);
        await Assert.That(error).IsSameReferenceAs(fault);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(value).IsEqualTo(0);
        await Assert.That(oldSource.Adds).IsEqualTo(1);
        await Assert.That(oldSource.Removes).IsEqualTo(1);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>A synchronous DP-subscription callout can clear the pending target before its token returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DependencySubscriptionReturnedAfterClearCannotPublish()
    {
        var target = new DependencyObject();
        var source = new NumberSource { Subscribing = () => BindingOperations.ClearBinding(target, ValueProperty) };
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        source.Number = LaterValue;
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        await Assert.That(value).IsEqualTo(0);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Source notifications during conversion invalidate a stale transfer without losing the newer input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterNotificationDrainsLatestSource()
    {
        var source = new NotificationSource();
        var converter = new CallbackConverter();
        var once = true;
        converter.Converting = value =>
        {
            if (once)
            {
                once = false;
                source.Number = ChangedValue;
            }

            return value;
        };
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source, converter: converter));
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(value).IsEqualTo(ChangedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(converter.Calls).IsEqualTo(TwoTransfers);
    }

    /// <summary>A getter that always notifies is bounded by the existing transfer drain rather than recursive observer refresh.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterSelfNotificationFailsFinitelyAndReleasesToken()
    {
        var source = new NotificationSource();
        Action? repeat = null;
        repeat = () =>
        {
            source.Reading = repeat;
            source.Raise();
        };
        source.Reading = repeat;
        var target = new DependencyObject();
        var error = Capture(() => BindingOperations.SetBinding(target, ValueProperty, Define(source)));
        var raw = target.ReadLocalValue(ValueProperty);
        var value = target.GetValue(ValueProperty);
        await Assert.That(error).IsTypeOf<InvalidOperationException>();
        await Assert.That(source.Reads).IsEqualTo(TransferLimit);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(value).IsEqualTo(0);
    }

    /// <summary>Later failure preserves the installed owner and its accepted base, allowing a later healthy event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterConversionFailurePreservesBindingAndRecovers()
    {
        var source = new NotificationSource();
        var converter = new CallbackConverter();
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source, converter: converter));
        var fault = new InvalidOperationException("later conversion failure");
        converter.Converting = _ => throw fault;
        var error = Capture(() => source.Number = ChangedValue);
        var previous = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        converter.Converting = null;
        source.Number = LaterValue;
        var recovered = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(error).IsSameReferenceAs(fault);
        await Assert.That(previous).IsEqualTo(InitialValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(recovered).IsEqualTo(LaterValue);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
    }

    /// <summary>Remove callback rebind wins even when that same callback throws the first original error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalRebindPreservesNewOwnerAndOriginalFailure()
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        var next = new NotificationSource { Number = ChangedValue };
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var fault = new InvalidOperationException("original remove failure");
        source.Removing = () =>
        {
            _ = BindingOperations.SetBinding(target, ValueProperty, Define(next));
            throw fault;
        };
        var error = Capture(() => BindingOperations.ClearBinding(target, ValueProperty));
        var owner = BindingOperations.GetBindingBase(target, ValueProperty) as Binding;
        next.Number = LaterValue;
        var value = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(error).IsSameReferenceAs(fault);
        await Assert.That(owner?.Source).IsSameReferenceAs(next);
        await Assert.That(value).IsEqualTo(LaterValue);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(next.Adds).IsEqualTo(1);
        await Assert.That(next.Removes).IsEqualTo(1);
    }

    /// <summary>The newly supported direction replaces a former OneTime owner with a genuinely subscribed live owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportedOneWayReplacesOneTimeWithoutLeakingEitherOwner()
    {
        var target = new DependencyObject();
        var old = new NotificationSource();
        var prior = Define(old);
        prior.Mode = BindingMode.OneTime;
        var original = BindingOperations.SetBinding(target, ValueProperty, prior);
        var next = new NotificationSource { Number = ChangedValue };
        var current = BindingOperations.SetBinding(target, ValueProperty, Define(next));
        old.Number = LaterValue;
        next.Number = NewOwnerValue;
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        original.Dispose();
        var stillCurrent = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(value).IsEqualTo(NewOwnerValue);
        await Assert.That(raw).IsSameReferenceAs(current);
        await Assert.That(stillCurrent).IsSameReferenceAs(current);
        await Assert.That(old.Adds).IsEqualTo(0);
        await Assert.That(next.Adds).IsEqualTo(1);
        await Assert.That(next.Removes).IsEqualTo(1);
    }

    /// <summary>A pending DoNothing keeps its uncoerced provisional input and still receives the next real notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingDoNothingCoercesProvisionalInputThenAcceptsNotification()
    {
        var target = new ProjectionTarget();
        target.SetValue(ProjectionTarget.NumberProperty, ProvisionalValue);
        var source = new NotificationSource();
        var converter = new CallbackConverter { Converting = static _ => Binding.DoNothing };
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.NumberProperty, Define(source, converter: converter));
        target.Inputs.Clear();
        target.CoerceValue(ProjectionTarget.NumberProperty);
        var inputCount = target.Inputs.Count;
        var input = target.Inputs[0];
        var pending = target.GetValue(ProjectionTarget.NumberProperty);
        converter.Converting = null;
        source.Number = ChangedValue;
        var accepted = target.GetValue(ProjectionTarget.NumberProperty);
        var raw = target.ReadLocalValue(ProjectionTarget.NumberProperty);
        BindingOperations.ClearBinding(target, ProjectionTarget.NumberProperty);
        await Assert.That(inputCount).IsEqualTo(1);
        await Assert.That(input).IsEqualTo(ProvisionalValue);
        await Assert.That(pending).IsEqualTo(PendingValue);
        await Assert.That(accepted).IsEqualTo(AcceptedProjection);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(source.Removes).IsEqualTo(1);
    }

    /// <summary>The retained mutable definition cannot redirect the captured nonvisual mode, source or path during its add callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdmissionSnapshotsProducerPathAndModeBeforeCallbacks()
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        var other = new NotificationSource();
        var definition = Define(source);
        var failures = new List<Exception?>();
        source.Adding = () =>
        {
            failures.Add(Capture(() => definition.Source = other));
            failures.Add(Capture(() => definition.Mode = BindingMode.OneTime));
            failures.Add(Capture(() => definition.Path = new("DifferentProperty")));
            source.Number = ChangedValue;
        };
        _ = BindingOperations.SetBinding(target, ValueProperty, definition);
        source.Number = LaterValue;
        var value = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(value).IsEqualTo(LaterValue);
        await Assert.That(other.Reads).IsEqualTo(0);
        await Assert.That(other.Adds).IsEqualTo(0);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
    }
}
