// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Provides real protected hooks, logical snapshots and callback observations.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>The independent layout width.</summary>
    private const double LayoutWidth = 80;

    /// <summary>The independent layout height.</summary>
    private const double LayoutHeight = 60;

    /// <summary>Gets the bounded independent layout extent.</summary>
    private static Size Available => new(LayoutWidth, LayoutHeight);

    /// <summary>Creates ordinary controls with the same independent hook observations.</summary>
    /// <param name="userControl">Whether to exercise the inherited UserControl hook.</param>
    /// <returns>The actual owner, observations and protected logical accessor.</returns>
    private static (ContentControl Owner, HookLog Log, Func<object[]> Read) CreateOwner(bool userControl)
    {
        if (userControl)
        {
            var owner = new ObservedView();
            return (owner, owner.Log, owner.Read);
        }

        var control = new ObservedContent();
        return (control, control.Log, control.Read);
    }

    /// <summary>Copies the actual protected logical enumerator and releases it even on failure.</summary>
    /// <param name="iterator">The actual inherited logical enumerator.</param>
    /// <returns>The captured logical members.</returns>
    private static object[] ReadMembers(IEnumerator? iterator)
    {
        var result = new List<object>();
        try
        {
            while (iterator?.MoveNext() == true)
            {
                result.Add(iterator.Current);
            }
        }
        finally
        {
            (iterator as IDisposable)?.Dispose();
        }

        return result.ToArray();
    }

    /// <summary>Checks the one actual logical member without invoking application equality.</summary>
    /// <param name="members">The captured actual members.</param>
    /// <param name="expected">The expected retained identity.</param>
    /// <returns>Whether the single member is that identity.</returns>
    private static bool IsSingle(object[] members, object expected) => members.Length == 1 && ReferenceEquals(members[0], expected);

    /// <summary>Checks actual typed context payload identity without making an event-order assertion.</summary>
    /// <param name="change">The captured actual property change.</param>
    /// <param name="oldValue">The prior effective context.</param>
    /// <param name="newValue">The committed new effective context.</param>
    /// <returns>Whether property and both value identities match.</returns>
    private static bool IsContextChange(DependencyPropertyChangedEventArgs change, object? oldValue, object? newValue) =>
        ReferenceEquals(change.Property, FrameworkContentElement.DataContextProperty) && ReferenceEquals(change.OldValue, oldValue) && ReferenceEquals(change.NewValue, newValue);

    /// <summary>Captures a real mutation error without changing its identity.</summary>
    /// <param name="operation">The actual framework mutation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Gives a real application exception an independently recognizable original throw site.</summary>
    /// <param name="failure">The original exception.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ThrowFailure(Exception failure) => throw failure;

    /// <summary>Separates application virtual behavior from the framework's adoption state.</summary>
    private sealed class HookLog
    {
        /// <summary>Gets the actual protected callback entries.</summary>
        internal List<HookChange> Changes { get; } = new();

        /// <summary>Gets or sets a one-shot callback before the actual base call.</summary>
        internal Action? BeforeBase { get; set; }

        /// <summary>Gets or sets whether the application omits default adoption.</summary>
        internal bool OmitBase { get; set; }

        /// <summary>Gets or sets whether the actual base call is repeated.</summary>
        internal bool RepeatBase { get; set; }

        /// <summary>Gets or sets whether the application saves its base call until after the hook returns.</summary>
        internal bool DelayBase { get; set; }

        /// <summary>Gets the actual saved protected base invocation.</summary>
        internal Action? DelayedBase { get; private set; }

        /// <summary>Records the callback and invokes only the application's chosen real base path.</summary>
        /// <param name="oldContent">The actual old effective value.</param>
        /// <param name="newContent">The actual new effective value.</param>
        /// <param name="baseCall">The actual protected base invocation.</param>
        internal void Invoke(object? oldContent, object? newContent, Action baseCall)
        {
            Changes.Add(new(oldContent, newContent));
            var callback = BeforeBase;
            BeforeBase = null;
            callback?.Invoke();
            if (OmitBase)
            {
                return;
            }

            if (DelayBase)
            {
                DelayedBase = baseCall;
                return;
            }

            baseCall();
            if (!RepeatBase)
            {
                return;
            }

            baseCall();
        }
    }

    /// <summary>Uses the canonical ContentControl hook and logical enumerator.</summary>
    private class ObservedContent : ContentControl
    {
        /// <summary>Initializes a new instance of the <see cref="ObservedContent"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        internal ObservedContent() => OverridesDefaultStyle = true;

        /// <summary>Gets observations independent of logical membership storage.</summary>
        internal HookLog Log { get; } = new();

        /// <summary>Reads the actual inherited logical enumerator.</summary>
        /// <returns>The actual logical members.</returns>
        internal object[] Read() => ReadMembers(LogicalChildren);

        /// <summary>Invokes the actual base hook independently of property publication.</summary>
        /// <param name="oldContent">The supplied old logical child.</param>
        /// <param name="newContent">The supplied new logical child.</param>
        internal void InvokeBase(object? oldContent, object? newContent) => base.OnContentChanged(oldContent!, newContent!);

        /// <inheritdoc/>
        protected override void OnContentChanged(object oldContent, object newContent) =>
            Log.Invoke(oldContent, newContent, () => base.OnContentChanged(oldContent, newContent));
    }

    /// <summary>Uses the same canonical hook inherited through an ordinary UserControl.</summary>
    private sealed class ObservedView : UserControl
    {
        /// <summary>Initializes a new instance of the <see cref="ObservedView"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        internal ObservedView() => OverridesDefaultStyle = true;

        /// <summary>Gets observations independent of logical membership storage.</summary>
        internal HookLog Log { get; } = new();

        /// <summary>Reads the actual inherited logical enumerator.</summary>
        /// <returns>The actual logical members.</returns>
        internal object[] Read() => ReadMembers(LogicalChildren);

        /// <inheritdoc/>
        protected override void OnContentChanged(object oldContent, object newContent) =>
            Log.Invoke(oldContent, newContent, () => base.OnContentChanged(oldContent, newContent));
    }

    /// <summary>Counts real notifications without folding an asynchronously mutated local.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the actual callback count.</summary>
        internal int Value { get; set; }
    }

    /// <summary>Observes real dependency-property storage notifications.</summary>
    /// <param name="onNext">The actual callback.</param>
    private sealed class ChangeObserver(Action<ReactivePropertyChange<object?>> onNext) : IObserver<ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(ReactivePropertyChange<object?> value) => onNext(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }

    /// <summary>Retains actual initial and subsequent inherited context notifications.</summary>
    private sealed class ContextObserver : IObserver<object?>
    {
        /// <summary>Gets actual observed values in delivery order.</summary>
        internal List<object?> Values { get; } = new();

        /// <inheritdoc/>
        public void OnNext(object? value) => Values.Add(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }

    /// <summary>Records actual nonvisual logical-parent publication.</summary>
    private sealed class ContentNode : FrameworkContentElement
    {
        /// <summary>Gets the real logical-parent notifications.</summary>
        internal int ParentChanges { get; private set; }

        /// <summary>Gets or sets an application callback after actual parent refresh.</summary>
        internal Action? ParentChanged { get; set; }

        /// <inheritdoc/>
        protected override void OnParentChanged()
        {
            base.OnParentChanged();
            ParentChanges++;
            ParentChanged?.Invoke();
        }
    }

    /// <summary>Observes the exact public protected callback payload.</summary>
    /// <param name="Old">The captured old effective value.</param>
    /// <param name="New">The captured new effective value.</param>
    private sealed record HookChange(object? Old, object? New);
}
