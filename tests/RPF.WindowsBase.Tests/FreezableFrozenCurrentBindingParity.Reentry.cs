// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF copy cursors when an earlier child mutates later entries.</summary>
public sealed class FreezableFrozenCurrentBindingParity
{
    /// <summary>The replacement written by the child.</summary>
    private const string Replacement = "replacement";

    /// <summary>The value used when adding an entry.</summary>
    private const string AddedValue = "added";

    /// <summary>The projected current binding value.</summary>
    private const string CurrentValue = "current";

    /// <summary>The inserted value before the child.</summary>
    private const string BeforeValue = "before";

    /// <summary>The number of child copies when two entries reference a mutable child.</summary>
    private const int RepeatedChildCopies = 2;

    /// <summary>The child entry, registered before the bound value to control copy order.</summary>
    private static readonly DependencyProperty ChildProperty = DependencyProperty.RegisterAttached("Child", typeof(object), typeof(FreezableFrozenCurrentBindingParity));

    /// <summary>The bound entry modified while copying the child.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(object), typeof(FreezableFrozenCurrentBindingParity));

    /// <summary>An unrelated entry added during copying.</summary>
    private static readonly DependencyProperty LaterProperty = DependencyProperty.RegisterAttached("Later", typeof(object), typeof(FreezableFrozenCurrentBindingParity));

    /// <summary>Mutations performed while a child is copied.</summary>
    public enum CursorMutation
    {
        /// <summary>Insert an entry before the child.</summary>
        InsertBefore,
        /// <summary>Insert an entry after the existing entries.</summary>
        InsertAfter,
        /// <summary>Remove the middle entry.</summary>
        RemoveMiddle,
        /// <summary>Remove and restore the middle entry.</summary>
        ReinsertMiddle,
        /// <summary>Remove the child entry.</summary>
        RemoveChild,
        /// <summary>Remove and replace the child entry.</summary>
        ReinsertChild,
        /// <summary>Grow the entry array after the child.</summary>
        GrowAfter,
        /// <summary>Insert before the child and grow the entry array.</summary>
        GrowBefore,
        /// <summary>Grow the entry array before inserting before the child.</summary>
        GrowThenBefore,
        /// <summary>Insert and then remove the entry before the child.</summary>
        InsertThenRemoveBefore,
        /// <summary>Remove and restore the original middle value.</summary>
        RestoreMiddle,
        /// <summary>Grow the array before removing the middle entry.</summary>
        GrowThenRemoveMiddle,
        /// <summary>Grow the array before removing the child entry.</summary>
        GrowThenRemoveChild,
        /// <summary>Grow the array before removing the final original entry.</summary>
        GrowThenRemoveTail,
        /// <summary>Grow the array, insert before the child, then freeze the source.</summary>
        GrowThenBeforeAndFreeze,
    }

    /// <summary>The dependency-property copy methods sharing the native entry cursor.</summary>
    public enum CopyKind
    {
        /// <summary>Copies base values into a mutable instance.</summary>
        Clone,
        /// <summary>Copies current values into a mutable instance.</summary>
        CloneCurrentValue,
        /// <summary>Copies base values into a frozen instance.</summary>
        GetAsFrozen,
        /// <summary>Copies current values into a frozen instance.</summary>
        GetCurrentValueAsFrozen,
    }

    /// <summary>Replacing the later binding during child copying yields a copy of the replacement.</summary>
    /// <param name="kind">The copy method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyChildReplacesLaterBindingCopiesReplacement(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind)
    {
        var (root, child) = CreateBoundRoot();
        child.OnCreate = () => root.SetValue(ValueProperty, Replacement);

        var copy = Copy(root, kind);

        await Assert.That(copy.IsFrozen).IsEqualTo(IsFrozenCopy(kind));
        await Assert.That(copy.GetValue(ValueProperty)).IsEqualTo(Replacement);
        await Assert.That(BindingOperations.GetBindingExpression(copy, ValueProperty)).IsNull();
        await Assert.That(root.IsFrozen).IsFalse();
        await Assert.That(root.GetValue(ValueProperty)).IsEqualTo(Replacement);
        await Assert.That(BindingOperations.GetBindingExpression(root, ValueProperty)).IsNull();
    }

    /// <summary>Clearing the later binding during child copying fails after clearing the source entry.</summary>
    /// <param name="kind">The copy method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyChildClearsLaterBindingThrowsIndexOutOfRange(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind)
    {
        var (root, child) = CreateBoundRoot();
        child.OnCreate = () => root.ClearValue(ValueProperty);

        var failure = CaptureFailure(() => Copy(root, kind));

        await Assert.That(failure).IsTypeOf<IndexOutOfRangeException>();
        await Assert.That(root.IsFrozen).IsFalse();
        await Assert.That(root.GetValue(ValueProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpression(root, ValueProperty)).IsNull();
    }

    /// <summary>A current projection fails base-value copies while current-value copies snapshot the scalar.</summary>
    /// <param name="kind">The copy method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyChildSetsLaterCurrentValueSeparatesBaseAndCurrentCopies(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind)
    {
        var (root, child) = CreateBoundRoot();
        var expression = BindingOperations.GetBindingExpression(root, ValueProperty);
        child.OnCreate = () => root.SetCurrentValue(ValueProperty, CurrentValue);

        Probe? copy = null;
        var failure = CaptureFailure(() => copy = Copy(root, kind));
        var baseCopy = kind is CopyKind.Clone or CopyKind.GetAsFrozen;

        await Assert.That(failure?.GetType()).IsEqualTo(baseCopy ? typeof(InvalidCastException) : null);
        await Assert.That(root.IsFrozen).IsFalse();
        await Assert.That(root.GetValue(ValueProperty)).IsEqualTo(CurrentValue);
        await Assert.That(BindingOperations.GetBindingExpression(root, ValueProperty)).IsSameReferenceAs(expression);
        if (baseCopy)
        {
            return;
        }

        await Assert.That(copy).IsNotNull();
        await Assert.That(copy!.GetValue(ValueProperty)).IsEqualTo(CurrentValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(IsFrozenCopy(kind));
        await Assert.That(BindingOperations.GetBindingExpression(copy, ValueProperty)).IsNull();
    }

    /// <summary>Adding a later entry retains base-copy expressions while current copies snapshot the bound scalar.</summary>
    /// <param name="kind">The copy method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyChildAddsEntryPreservesBindingCopyBehavior(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind)
    {
        var (root, child) = CreateBoundRoot();
        var expression = BindingOperations.GetBindingExpression(root, ValueProperty);
        child.OnCreate = () => root.SetValue(LaterProperty, AddedValue);

        Probe? copy = null;
        var failure = CaptureFailure(() => copy = Copy(root, kind));

        await Assert.That(failure?.GetType()).IsEqualTo(kind == CopyKind.GetAsFrozen ? typeof(InvalidOperationException) : null);
        await Assert.That(root.IsFrozen).IsFalse();
        await Assert.That(root.GetValue(LaterProperty)).IsEqualTo(AddedValue);
        await Assert.That(BindingOperations.GetBindingExpression(root, ValueProperty)).IsSameReferenceAs(expression);
        if (kind == CopyKind.GetAsFrozen)
        {
            return;
        }

        await Assert.That(copy).IsNotNull();
        await Assert.That(copy!.GetValue(ValueProperty)).IsEqualTo("initial");
        await Assert.That(copy.GetValue(LaterProperty)).IsNull();
        await Assert.That(copy.IsFrozen).IsEqualTo(IsFrozenCopy(kind));
        await Assert.That(BindingOperations.GetBindingExpression(copy, ValueProperty) is not null).IsEqualTo(kind == CopyKind.Clone);
    }

    /// <summary>Copying follows the captured entry cursor when a child changes the source's entries.</summary>
    /// <param name="mutation">The source mutation made by the child's creation callback.</param>
    /// <param name="kind">The copy method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyUsesCapturedEntryCursor(
        [Matrix(
            CursorMutation.InsertBefore,
            CursorMutation.InsertAfter,
            CursorMutation.RemoveMiddle,
            CursorMutation.ReinsertMiddle,
            CursorMutation.RemoveChild,
            CursorMutation.ReinsertChild,
            CursorMutation.GrowAfter,
            CursorMutation.GrowBefore,
            CursorMutation.GrowThenBefore,
            CursorMutation.InsertThenRemoveBefore,
            CursorMutation.RestoreMiddle,
            CursorMutation.GrowThenRemoveMiddle,
            CursorMutation.GrowThenRemoveChild,
            CursorMutation.GrowThenRemoveTail,
            CursorMutation.GrowThenBeforeAndFreeze)] CursorMutation mutation,
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind)
    {
        var root = new Probe();
        var child = new Probe();
        root.SetValue(CursorProperties.Child, child);
        root.SetValue(CursorProperties.Middle, "middle");
        root.SetValue(CursorProperties.Tail, "tail");
        var calls = 0;
        child.OnCreate = () =>
        {
            calls++;
            if (calls != 1)
            {
                return;
            }

            MutateCursor(root, mutation);
        };

        Probe? copy = null;
        var failure = CaptureFailure(() => copy = Copy(root, kind));
        var removed = mutation is CursorMutation.RemoveMiddle or CursorMutation.RemoveChild;
        var insertedBefore = IsInsertionBefore(mutation);
        var frozenSource = mutation == CursorMutation.GrowThenBeforeAndFreeze;
        var reusedChild = frozenSource && IsFrozenCopy(kind);

        await Assert.That(failure?.GetType()).IsEqualTo(removed ? typeof(IndexOutOfRangeException) : null);
        const int shiftedCalls = 2;
        await Assert.That(calls).IsEqualTo(insertedBefore && !reusedChild ? shiftedCalls : 1);
        await Assert.That(root.IsFrozen).IsEqualTo(frozenSource);
        if (removed)
        {
            return;
        }

        await Assert.That(copy).IsNotNull();
        await AssertCursorCopy(copy!, mutation, insertedBefore, IsFrozenCopy(kind));
        if (!frozenSource)
        {
            return;
        }

        await Assert.That(child.IsFrozen).IsTrue();
        await Assert.That(copy!.GetValue(CursorProperties.Child)).IsNotSameReferenceAs(child);
        await Assert.That(ReferenceEquals(copy.GetValue(CursorProperties.Middle), child)).IsEqualTo(reusedChild);
    }

    /// <summary>Each mutable child entry is copied independently; frozen-copy methods reuse already frozen children.</summary>
    /// <param name="kind">The copy method.</param>
    /// <param name="freezeChild">Whether the shared source child is already frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopySharedChildPreservesNativePerEntryIdentity(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind,
        [Matrix(false, true)] bool freezeChild)
    {
        var child = new Probe();
        var calls = 0;
        child.OnCreate = () => calls++;
        if (freezeChild)
        {
            child.Freeze();
        }

        var root = new Probe();
        root.SetValue(CursorProperties.Child, child);
        root.SetValue(CursorProperties.Middle, child);

        var copy = Copy(root, kind);
        var first = (Probe)copy.GetValue(CursorProperties.Child)!;
        var second = (Probe)copy.GetValue(CursorProperties.Middle)!;
        var frozen = IsFrozenCopy(kind);
        var reused = freezeChild && frozen;
        var observations = (
            ReferenceEquals(first, second),
            ReferenceEquals(first, child),
            ReferenceEquals(second, child),
            first.IsFrozen,
            second.IsFrozen,
            copy.IsFrozen,
            root.IsFrozen,
            child.IsFrozen);

        await Assert.That(calls).IsEqualTo(reused ? 0 : RepeatedChildCopies);
        await Assert.That(observations).IsEqualTo((reused, reused, reused, frozen, frozen, frozen, false, freezeChild));
    }

    /// <summary>A shifted object entry is validated against the captured integer property before later entries are copied.</summary>
    /// <param name="kind">The copy method.</param>
    /// <param name="freezeSource">Whether to grow the source storage and freeze it before copying resumes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CopyShiftedEntryRejectsValueAgainstCapturedPropertyType(
        [Matrix(CopyKind.Clone, CopyKind.CloneCurrentValue, CopyKind.GetAsFrozen, CopyKind.GetCurrentValueAsFrozen)] CopyKind kind,
        [Matrix(false, true)] bool freezeSource)
    {
        const int initial = 7;
        const int replacement = 9;
        var root = new Probe();
        var child = new Probe();
        root.SetValue(TypedCursorProperties.Child, child);
        root.SetValue(TypedCursorProperties.Middle, initial);
        root.SetValue(TypedCursorProperties.Tail, "tail");
        var calls = 0;
        child.OnCreate = () =>
        {
            calls++;
            if (calls != 1)
            {
                return;
            }

            if (freezeSource)
            {
                foreach (var property in TypedCursorProperties.Added)
                {
                    root.SetValue(property, AddedValue);
                }
            }

            root.SetValue(TypedCursorProperties.Before, BeforeValue);
            if (!freezeSource)
            {
                return;
            }

            root.SetValue(TypedCursorProperties.Middle, replacement);
            root.Freeze();
        };

        var failure = CaptureFailure(() => Copy(root, kind));
        var observations = (
            root.IsFrozen,
            child.IsFrozen,
            root.GetValue(TypedCursorProperties.Middle),
            root.GetValue(TypedCursorProperties.Tail));

        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(calls).IsEqualTo(freezeSource && IsFrozenCopy(kind) ? 1 : RepeatedChildCopies);
        await Assert.That(observations).IsEqualTo((freezeSource, freezeSource, (object)(freezeSource ? replacement : initial), (object)"tail"));
    }

    /// <summary>Checks the copied entries after a cursor mutation.</summary>
    /// <param name="copy">The frozen copy.</param>
    /// <param name="mutation">The source mutation.</param>
    /// <param name="insertedBefore">Whether insertion shifted the captured cursor.</param>
    /// <param name="frozen">Whether the copy method freezes the result.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertCursorCopy(Probe copy, CursorMutation mutation, bool insertedBefore, bool frozen)
    {
        const string middle = "middle";
        const string newMiddle = "new-middle";
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(copy.GetValue(CursorProperties.Before)).IsNull();
        await Assert.That(copy.GetValue(CursorProperties.Added[0])).IsNull();
        await Assert.That(copy.GetValue(CursorProperties.Added[63])).IsNull();
        await Assert.That(copy.GetValue(CursorProperties.Child)).IsTypeOf<Probe>();
        if (insertedBefore)
        {
            await Assert.That(copy.GetValue(CursorProperties.Middle)).IsTypeOf<Probe>();
            await Assert.That(copy.GetValue(CursorProperties.Tail)).IsEqualTo(
                mutation is CursorMutation.GrowBefore or CursorMutation.GrowThenBefore or CursorMutation.GrowThenBeforeAndFreeze ? newMiddle : middle);
            return;
        }

        if (IsGrowthRemoval(mutation))
        {
            await Assert.That(copy.GetValue(CursorProperties.Middle)).IsEqualTo(mutation == CursorMutation.GrowThenRemoveTail ? middle : "tail");
            await Assert.That(copy.GetValue(CursorProperties.Tail)).IsEqualTo(AddedValue);
            return;
        }

        await Assert.That(copy.GetValue(CursorProperties.Middle)).IsEqualTo(mutation is CursorMutation.ReinsertMiddle or CursorMutation.GrowAfter ? newMiddle : middle);
        await Assert.That(copy.GetValue(CursorProperties.Tail)).IsEqualTo("tail");
    }

    /// <summary>Copies one probe through the selected public method.</summary>
    /// <param name="source">The source probe.</param>
    /// <param name="kind">The copy method.</param>
    /// <returns>The copied probe.</returns>
    private static Probe Copy(Probe source, CopyKind kind) => (Probe)(kind switch
    {
        CopyKind.Clone => source.Clone(),
        CopyKind.CloneCurrentValue => source.CloneCurrentValue(),
        CopyKind.GetAsFrozen => source.GetAsFrozen(),
        CopyKind.GetCurrentValueAsFrozen => source.GetCurrentValueAsFrozen(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    });

    /// <summary>Checks whether a copy method freezes its result.</summary>
    /// <param name="kind">The copy method.</param>
    /// <returns>Whether the result is frozen.</returns>
    private static bool IsFrozenCopy(CopyKind kind) => kind is CopyKind.GetAsFrozen or CopyKind.GetCurrentValueAsFrozen;

    /// <summary>Identifies mutations that shift the original child cursor forward.</summary>
    /// <param name="mutation">The source mutation.</param>
    /// <returns>Whether an entry is inserted before the child.</returns>
    private static bool IsInsertionBefore(CursorMutation mutation) =>
        mutation is CursorMutation.InsertBefore or CursorMutation.GrowBefore or CursorMutation.GrowThenBefore or CursorMutation.GrowThenBeforeAndFreeze;

    /// <summary>Identifies removals performed after replacing the original entry array.</summary>
    /// <param name="mutation">The source mutation.</param>
    /// <returns>Whether an original entry is removed after growth.</returns>
    private static bool IsGrowthRemoval(CursorMutation mutation) =>
        mutation is CursorMutation.GrowThenRemoveMiddle or CursorMutation.GrowThenRemoveChild or CursorMutation.GrowThenRemoveTail;

    /// <summary>Mutates the original entries during child creation.</summary>
    /// <param name="root">The original freezable.</param>
    /// <param name="mutation">The mutation to perform.</param>
    private static void MutateCursor(Probe root, CursorMutation mutation)
    {
        if (mutation == CursorMutation.InsertThenRemoveBefore)
        {
            root.SetValue(CursorProperties.Before, BeforeValue);
            root.ClearValue(CursorProperties.Before);
            return;
        }

        if (mutation == CursorMutation.RestoreMiddle)
        {
            root.ClearValue(CursorProperties.Middle);
            root.SetValue(CursorProperties.Middle, "middle");
            return;
        }

        if (mutation == CursorMutation.InsertBefore)
        {
            root.SetValue(CursorProperties.Before, BeforeValue);
            return;
        }

        if (mutation == CursorMutation.InsertAfter)
        {
            root.SetValue(CursorProperties.Added[0], AddedValue);
            return;
        }

        if (mutation is CursorMutation.RemoveMiddle or CursorMutation.ReinsertMiddle or CursorMutation.RemoveChild or CursorMutation.ReinsertChild)
        {
            MutateRemovedEntry(root, mutation);
            return;
        }

        GrowCursorEntries(root, mutation);
    }

    /// <summary>Grows the source storage before applying the remaining cursor mutation.</summary>
    /// <param name="root">The original freezable.</param>
    /// <param name="mutation">The mutation around array growth.</param>
    private static void GrowCursorEntries(Probe root, CursorMutation mutation)
    {
        if (mutation == CursorMutation.GrowBefore)
        {
            root.SetValue(CursorProperties.Before, BeforeValue);
        }

        foreach (var property in CursorProperties.Added)
        {
            root.SetValue(property, AddedValue);
        }

        if (IsGrowthRemoval(mutation))
        {
            root.ClearValue(mutation switch
            {
                CursorMutation.GrowThenRemoveChild => CursorProperties.Child,
                CursorMutation.GrowThenRemoveTail => CursorProperties.Tail,
                _ => CursorProperties.Middle,
            });
            return;
        }

        if (mutation is CursorMutation.GrowThenBefore or CursorMutation.GrowThenBeforeAndFreeze)
        {
            root.SetValue(CursorProperties.Before, BeforeValue);
        }

        root.SetValue(CursorProperties.Middle, "new-middle");
        if (mutation != CursorMutation.GrowThenBeforeAndFreeze)
        {
            return;
        }

        root.Freeze();
    }

    /// <summary>Removes and optionally restores an original entry.</summary>
    /// <param name="root">The original freezable.</param>
    /// <param name="mutation">The requested removal.</param>
    private static void MutateRemovedEntry(Probe root, CursorMutation mutation)
    {
        var middle = mutation is CursorMutation.RemoveMiddle or CursorMutation.ReinsertMiddle;
        var property = middle ? CursorProperties.Middle : CursorProperties.Child;
        root.ClearValue(property);
        if (mutation is not (CursorMutation.ReinsertMiddle or CursorMutation.ReinsertChild))
        {
            return;
        }

        root.SetValue(property, middle ? "new-middle" : "new-child");
    }

    /// <summary>Creates a child entry followed by a one-way bound entry.</summary>
    /// <returns>The root and child used by the test.</returns>
    private static (Probe Root, Probe Child) CreateBoundRoot()
    {
        var root = new Probe();
        var child = new Probe();
        root.SetValue(ChildProperty, child);
        _ = BindingOperations.SetBinding(root, ValueProperty, new Binding(nameof(BindingSource.Value)) { Source = new BindingSource(), Mode = BindingMode.OneWay });
        return (root, child);
    }

    /// <summary>Captures the operation's exception for an exact type assertion.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception, or null when the operation succeeds.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Registers entries in a fixed order for the cursor tests.</summary>
    private static class CursorProperties
    {
        /// <summary>An initially absent entry before the child.</summary>
        internal static readonly DependencyProperty Before = Register(nameof(Before));

        /// <summary>The child copied first.</summary>
        internal static readonly DependencyProperty Child = Register(nameof(Child));

        /// <summary>The middle source entry.</summary>
        internal static readonly DependencyProperty Middle = Register(nameof(Middle));

        /// <summary>The final original source entry.</summary>
        internal static readonly DependencyProperty Tail = Register(nameof(Tail));

        /// <summary>Entries used to force array growth.</summary>
        internal static readonly DependencyProperty[] Added = CreateAdded();

        /// <summary>Registers the entries used to force array growth.</summary>
        /// <returns>The registered dependency properties.</returns>
        private static DependencyProperty[] CreateAdded()
        {
            var properties = new DependencyProperty[64];
            for (var index = 0; index < properties.Length; index++)
            {
                properties[index] = Register($"Added{index}");
            }

            return properties;
        }

        /// <summary>Registers one attached entry.</summary>
        /// <param name="name">The entry name.</param>
        /// <returns>The registered dependency property.</returns>
        private static DependencyProperty Register(string name) => DependencyProperty.RegisterAttached(name, typeof(object), typeof(CursorProperties));
    }

    /// <summary>Registers heterogeneous entries in the order needed to expose shifted-slot validation.</summary>
    private static class TypedCursorProperties
    {
        /// <summary>The initially absent entry before the child.</summary>
        internal static readonly DependencyProperty Before = DependencyProperty.RegisterAttached(nameof(Before), typeof(object), typeof(TypedCursorProperties));

        /// <summary>The initially assigned child.</summary>
        internal static readonly DependencyProperty Child = DependencyProperty.RegisterAttached(nameof(Child), typeof(object), typeof(TypedCursorProperties));

        /// <summary>The integer entry receiving the shifted child copy.</summary>
        internal static readonly DependencyProperty Middle = DependencyProperty.RegisterAttached(nameof(Middle), typeof(int), typeof(TypedCursorProperties), new(0));

        /// <summary>The string entry following the rejected integer assignment.</summary>
        internal static readonly DependencyProperty Tail = DependencyProperty.RegisterAttached(nameof(Tail), typeof(string), typeof(TypedCursorProperties));

        /// <summary>Later entries used to grow storage before shifting and freezing it.</summary>
        internal static readonly DependencyProperty[] Added = CreateAdded();

        /// <summary>Registers later entries after every original typed property.</summary>
        /// <returns>The growth properties.</returns>
        private static DependencyProperty[] CreateAdded()
        {
            var properties = new DependencyProperty[64];
            for (var index = 0; index < properties.Length; index++)
            {
                properties[index] = DependencyProperty.RegisterAttached($"Added{index}", typeof(object), typeof(TypedCursorProperties));
            }

            return properties;
        }
    }

    /// <summary>Provides a source for the one-way binding.</summary>
    private sealed class BindingSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value.</summary>
        public object? Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = "initial";
    }

    /// <summary>Runs a callback when a fresh copy is created.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets or sets the copy-creation callback.</summary>
        internal Action? OnCreate { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe();
        }
    }
}
