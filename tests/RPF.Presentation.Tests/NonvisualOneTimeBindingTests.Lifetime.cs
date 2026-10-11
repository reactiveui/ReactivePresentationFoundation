// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises physical-thread ownership, force refresh and real retained-source lifetimes.</summary>
public sealed partial class NonvisualOneTimeBindingTests
{
    /// <summary>Foreign mutation and effective reads fail while content binding identity remains readable.</summary>
    /// <param name="content">Whether the owner is nonvisual content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PhysicalForeignThreadCannotReplaceClearOrRefresh(bool content)
    {
        DependencyObject target = content ? new FrameworkContentElement() : new DependencyObject();
        var source = new ValueSource();
        var expression = BindingOperations.SetBinding(target, PlainProperty, Define(source));
        var reads = source.Reads;
        var failures = new List<Exception?>();
        Exception? getterFailure = null;
        BindingExpressionBase? found = null;
        var thread = new Thread(() =>
        {
            getterFailure = Capture(() => found = BindingOperations.GetBindingExpressionBase(target, PlainProperty));
            failures.Add(Capture(() => BindingOperations.ClearBinding(target, PlainProperty)));
            failures.Add(Capture(() => BindingOperations.SetBinding(target, PlainProperty, Define(source))));
            failures.Add(Capture(expression.UpdateTarget));
            failures.Add(Capture(() => target.ReadLocalValue(PlainProperty)));
        }) { IsBackground = true };
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(ThreadJoinSeconds));
        var rejected = joined && failures.Count == ForeignOperationCount - 1 && failures.TrueForAll(static error => error is InvalidOperationException);
        var expectedLookup = content
            ? getterFailure is null && ReferenceEquals(found, expression)
            : getterFailure is InvalidOperationException;
        var retained = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        BindingOperations.ClearBinding(target, PlainProperty);
        await Assert.That(joined).IsTrue();
        await Assert.That(rejected).IsTrue();
        await Assert.That(expectedLookup).IsTrue();
        await Assert.That(retained).IsSameReferenceAs(expression);
        await Assert.That(source.Reads).IsEqualTo(reads);
        await Assert.That(source.Adds).IsEqualTo(0);
    }

    /// <summary>Source retention alone cannot retain a generic OneTime target through nonexistent producer hooks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedSourceReleasesUnrootedTargetWithHeldOwnerControl()
    {
        var lease = CreateLease();
        CollectReleased();
        var held = lease.TargetReference.IsAlive && lease.ExpressionReference.IsAlive;
        ReleaseLease(lease);
        CollectReleased();
        var dead = !lease.TargetReference.IsAlive && !lease.ExpressionReference.IsAlive;
        var source = lease.Source;
        source.Raise();
        var visualSource = new ValueSource();
        var visual = new FrameworkElement();
        var observingBinding = Define(visualSource);
        observingBinding.Mode = BindingMode.OneWay;
        _ = BindingOperations.SetBinding(visual, PlainProperty, observingBinding);
        var positiveRegistration = visualSource.Adds;
        BindingOperations.ClearBinding(visual, PlainProperty);
        await Assert.That(held).IsTrue();
        await Assert.That(dead).IsTrue();
        await Assert.That(source.Reads).IsEqualTo(1);
        await Assert.That(source.Adds).IsEqualTo(0);
        await Assert.That(source.Removes).IsEqualTo(0);
        await Assert.That(positiveRegistration > 0).IsTrue();
        await Assert.That(visualSource.Removes > 0).IsTrue();
        GC.KeepAlive(source);
    }

    /// <summary>A pending DoNothing can be force-coerced indefinitely and later accept a real source base.</summary>
    /// <param name="invalidate">Whether to force through InvalidateProperty.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingForceUsesChangingCoercionStateThenAcceptsTransfer(bool invalidate)
    {
        var target = new ProjectionTarget();
        target.SetValue(ProjectionTarget.Property, PreviousValue);
        var source = new ValueSource();
        var pending = true;
        var expression = BindingOperations.SetBinding(target, ProjectionTarget.Property, Define(source, new CallbackConverter(value => pending ? Binding.DoNothing : value)));
        target.CoerceOffset = ChangedOffset;
        var before = target.CoerceCalls;
        if (invalidate)
        {
            target.InvalidateProperty(ProjectionTarget.Property);
        }
        else
        {
            target.CoerceValue(ProjectionTarget.Property);
        }

        var forced = target.GetValue(ProjectionTarget.Property);
        var input = target.LastCoerceInput;
        var calls = target.CoerceCalls - before;
        pending = false;
        source.Value = ReplacementValue;
        expression.UpdateTarget();
        var refreshed = target.GetValue(ProjectionTarget.Property);
        expression.Dispose();
        var accepted = target.ReadLocalValue(ProjectionTarget.Property);
        await Assert.That(forced).IsEqualTo(ChangedOffset);
        await Assert.That(input).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(refreshed).IsEqualTo(RefreshedEffectiveValue);
        await Assert.That(accepted).IsEqualTo(ReplacementValue);
    }

    /// <summary>Actual effective child notifications use cached identity and do not force coercion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingChildSubpropertyKeepsDistinctRawAndEffectiveIdentities()
    {
        var rawChild = new SolidColorBrush(Colors.Blue);
        var effectiveChild = new SolidColorBrush(Colors.Red);
        var sourceChild = new SolidColorBrush(Colors.Yellow);
        var target = new ChildTarget { Replacement = effectiveChild };
        target.SetValue(ChildTarget.Property, rawChild);
        var definition = new Binding(nameof(ChildSource.Child))
        {
            Source = new ChildSource(sourceChild), Mode = BindingMode.OneTime,
            Converter = new CallbackConverter(static _ => Binding.DoNothing),
        };
        var expression = BindingOperations.SetBinding(target, ChildTarget.Property, definition);
        var beforeCoerce = target.Coercions;
        var beforeNotify = target.Notifications;
        effectiveChild.Color = Colors.Green;
        var notifications = target.Notifications - beforeNotify;
        var unforced = target.Coercions == beforeCoerce;
        target.CoerceValue(ChildTarget.Property);
        var forced = target.Coercions - beforeCoerce;
        var input = target.LastInput;
        var effective = target.GetValue(ChildTarget.Property);
        var local = target.ReadLocalValue(ChildTarget.Property);
        BindingOperations.ClearBinding(target, ChildTarget.Property);
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(unforced).IsTrue();
        await Assert.That(forced).IsEqualTo(1);
        await Assert.That(input).IsNull();
        await Assert.That(effective).IsSameReferenceAs(effectiveChild);
        await Assert.That(local).IsSameReferenceAs(expression);
    }

    /// <summary>Invalid assignment and read-only admission leave an already accepted expression untouched.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedValidationAndReadOnlyAdmissionHaveNoSourceEffects()
    {
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, PlainProperty, Define(new()));
        var invalid = Capture(() => target.SetValue(PlainProperty, new()));
        var key = DependencyProperty.RegisterAttachedReadOnly($"NonvisualReadOnly{Guid.NewGuid():N}", typeof(int), typeof(NonvisualOneTimeBindingTests), new(0));
        var source = new ValueSource();
        var readOnly = Capture(() => BindingOperations.SetBinding(target, key.DependencyProperty, Define(source)));
        var queried = BindingOperations.GetBindingExpressionBase(target, PlainProperty);
        BindingOperations.ClearBinding(target, PlainProperty);
        await Assert.That(invalid).IsTypeOf<ArgumentException>();
        await Assert.That(readOnly).IsTypeOf<ArgumentException>();
        await Assert.That(queried).IsSameReferenceAs(expression);
        await Assert.That(source.Reads).IsEqualTo(0);
        await Assert.That(source.Adds).IsEqualTo(0);
    }

    /// <summary>Creates the owning lifetime outside the collection caller's frame.</summary>
    /// <returns>The retained source and weak owner identities.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static LifetimeLease CreateLease()
    {
        var source = new ValueSource();
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, PlainProperty, Define(source));
        return new() { Source = source, Owner = target, TargetReference = new(target), ExpressionReference = new(expression) };
    }

    /// <summary>Ends the strong-owner frame before forced collection.</summary>
    /// <param name="lease">The independently retained source holder.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ReleaseLease(LifetimeLease lease) => lease.Owner = null;

    /// <summary>Collects a finite number of times after creation and release frames have returned.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "This bounded lifetime test deliberately forces collection after NoInlining frames return.")]
    private static void CollectReleased()
    {
        for (var round = 0; round < CollectionRounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Keeps the real source live while allowing its target's last external root to be released.</summary>
    private sealed class LifetimeLease
    {
        /// <summary>Gets the source retained across both collection phases.</summary>
        internal required ValueSource Source { get; init; }

        /// <summary>Gets or sets the deliberate positive owner root.</summary>
        internal DependencyObject? Owner { get; set; }

        /// <summary>Gets the weak target identity.</summary>
        internal required WeakReference TargetReference { get; init; }

        /// <summary>Gets the weak expression identity.</summary>
        internal required WeakReference ExpressionReference { get; init; }
    }
}
