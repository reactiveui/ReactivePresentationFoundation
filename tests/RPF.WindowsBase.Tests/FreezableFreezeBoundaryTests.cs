// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks freeze admission, reentry, and live slots retained by native iteration.</summary>
public sealed class FreezableFreezeBoundaryTests
{
    /// <summary>The scalar value stored for foreign-thread feasibility.</summary>
    private const int ScalarValue = 42;

    /// <summary>Identifies an empty mutable graph.</summary>
    private const string EmptyCase = "empty";

    /// <summary>Identifies an unmodified scalar local assignment.</summary>
    private const string ScalarCase = "scalar";

    /// <summary>Identifies an ordinary object local assignment.</summary>
    private const string ObjectCase = "object";

    /// <summary>Identifies an already frozen Freezable local assignment.</summary>
    private const string FrozenCase = "frozen";

    /// <summary>The checking depth used by a single guarded reentry.</summary>
    private const int SmallCheckingDepth = 2;

    /// <summary>The checking depth used by multilevel bounded reentry.</summary>
    private const int NestedCheckingDepth = 4;

    /// <summary>A bounded feasibility callback reruns the same node's virtual hook at each nested level.</summary>
    /// <param name="depth">The number of nested checking hooks.</param>
    /// <param name="permitsFreeze">The decision returned by each hook.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SmallCheckingDepth, true)]
    [Arguments(NestedCheckingDepth, false)]
    public async Task CheckingHookAllowsBoundedReentry(int depth, bool permitsFreeze)
    {
        var owner = new CheckingNode();
        bool? inner = null;
        owner.OnCheck = () =>
        {
            if (owner.CheckCalls < depth)
            {
                inner = owner.CanFreeze;
            }

            return permitsFreeze;
        };

        var result = owner.CanFreeze;

        await Assert.That(result).IsEqualTo(permitsFreeze);
        await Assert.That(inner).IsEqualTo((bool?)permitsFreeze);
        await Assert.That(owner.CheckCalls).IsEqualTo(depth);
    }

    /// <summary>A guarded feasibility hook can initiate one actual freeze before its outer check returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckingHookCanInitiateBoundedFreeze()
    {
        var owner = new CheckingNode();
        var entered = false;
        owner.OnCheck = () =>
        {
            if (entered)
            {
                return true;
            }

            entered = true;
            owner.Freeze();
            return true;
        };

        var result = owner.CanFreeze;

        await Assert.That(result).IsTrue();
        await Assert.That(owner.IsFrozen).IsTrue();
        await Assert.That(owner.CheckCalls).IsEqualTo(SmallCheckingDepth);
        await Assert.That(owner.PreparationCalls).IsEqualTo(1);
    }

    /// <summary>Foreign reference-property feasibility conservatively requires owner access, including boxed scalars.</summary>
    /// <param name="kind">The empty or raw local assignment being inspected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(EmptyCase)]
    [Arguments(ScalarCase)]
    [Arguments(ObjectCase)]
    [Arguments(FrozenCase)]
    public async Task PublicAndProtectedChecksHaveDifferentAccessBoundaries(string kind)
    {
        var node = new Node();
        if (kind != EmptyCase)
        {
            node.Value = kind switch
            {
                ScalarCase => ScalarValue,
                ObjectCase => new object(),
                FrozenCase => new Node().GetAsFrozen(),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
        }

        var canFreeze = false;
        Exception? publicFailure = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                canFreeze = node.CanFreeze;
            }
            catch (InvalidOperationException exception)
            {
                publicFailure = exception;
            }

            try
            {
                _ = Node.Check(node);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();

        if (kind == EmptyCase)
        {
            await Assert.That(publicFailure).IsNull();
            await Assert.That(canFreeze).IsTrue();
        }
        else
        {
            await Assert.That(publicFailure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The protected helper invokes the check hook even after a node is frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedCheckVisitsAlreadyFrozenNode()
    {
        var node = new Node();
        node.Freeze();
        var publicResult = node.CanFreeze;
        var protectedResult = Node.Check(node);

        await Assert.That(publicResult).IsTrue();
        await Assert.That(protectedResult).IsTrue();
        const int ExpectedChecks = 2;
        await Assert.That(node.CheckCalls).IsEqualTo(ExpectedChecks);
    }

    /// <summary>Reentrant preparation keeps the outer notification waves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReenteredOwnerRetainsOuterNotificationWaves()
    {
        var child = new Node();
        var owner = new Node { First = child };
        var before = owner.ChangeCalls;
        child.Changed += (_, _) => owner.Freeze();

        owner.Freeze();

        const int ExpectedChanges = 5;
        await Assert.That(owner.ChangeCalls - before).IsEqualTo(ExpectedChanges);
    }

    /// <summary>Inserting before the last captured numeric slot freezes the newly occupying child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertionBeforeLastSlotFreezesLiveOccupant()
    {
        var first = new Node();
        var middle = new Node();
        var last = new Node();
        var owner = new Node { First = first, Last = last };
        first.Changed += (_, _) => owner.Middle = middle;

        owner.Freeze();

        await Assert.That(middle.IsFrozen).IsTrue();
        await Assert.That(last.IsFrozen).IsFalse();
    }

    /// <summary>Values with a dispatcher veto freezing regardless of whether they are dependency objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonFreezableAdmissionUsesDispatcherAffinity()
    {
        var detached = new DependencyObject();
        var detach = typeof(DispatcherObject).GetMethod("DetachFromDispatcher", BindingFlags.Instance | BindingFlags.NonPublic)!;
        _ = detach.Invoke(detached, null);
        var owner = new Node { Value = new AffineValue() };
        var affineResult = owner.CanFreeze;
        owner.Value = detached;
        var detachedResult = owner.CanFreeze;
        owner.Freeze();

        await Assert.That(affineResult).IsFalse();
        await Assert.That(detachedResult).IsTrue();
        await Assert.That(owner.IsFrozen).IsTrue();
    }

    /// <summary>A child inserted beyond the captured slots can later invalidate its frozen owner's metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateChildFreezeInvalidatesFrozenOwner()
    {
        var first = new Node();
        var late = new Node();
        var owner = new Node { First = first };
        first.Changed += (_, _) => owner.Last = late;
        owner.Freeze();
        var wasFrozen = late.IsFrozen;
        var before = owner.LastNotifications;

        late.Freeze();

        await Assert.That(wasFrozen).IsFalse();
        await Assert.That(owner.LastNotifications - before).IsEqualTo(1);
    }

    /// <summary>A collection checks each explicit occurrence and captures the initial loop count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionFreezesOnlyInitiallyOccupiedItems()
    {
        var first = new Node();
        var last = new Node();
        var late = new Node();
        var collection = new FreezableCollection<Node> { first, last };
        first.Changed += (_, _) => collection.Add(late);

        collection.Freeze();

        await Assert.That(first.CheckCalls).IsEqualTo(1);
        await Assert.That(last.CheckCalls).IsEqualTo(1);
        await Assert.That(last.IsFrozen).IsTrue();
        await Assert.That(late.IsFrozen).IsFalse();
        const int ExpectedCount = 3;
        await Assert.That(collection.Count).IsEqualTo(ExpectedCount);
    }

    /// <summary>Earlier publication cannot permit an active descendant hook to recurse without further progress.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentryFromActiveDescendantHookRemainsBounded()
    {
        var first = new Node();
        var last = new Node();
        var owner = new Node { First = first, Last = last };
        Exception? failure = null;
        last.Preparing = () =>
        {
            try
            {
                owner.Freeze();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }
        };

        owner.Freeze();

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(first.IsFrozen && last.IsFrozen && owner.IsFrozen).IsTrue();
    }

    /// <summary>Malformed recursive feasibility hooks fail with a recoverable exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveCheckingHookIsBoundedAndCanRecover()
    {
        var owner = new CheckingNode();
        owner.OnCheck = () => owner.CanFreeze;
        Exception? failure = null;
        try
        {
            _ = owner.CanFreeze;
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        owner.OnCheck = null;
        owner.Freeze();

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(owner.IsFrozen).IsTrue();
    }

    /// <summary>Previously observed fallback identities are resolved again before freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObservedFallbackPublishesLiveValidatedChild()
    {
        var first = new Node();
        var second = new Node();
        var owner = new FallbackOwner(first);
        _ = owner.GetValue(FallbackOwner.ValueProperty);
        owner.Replace(second);

        owner.Freeze();

        await Assert.That(first.IsFrozen).IsFalse();
        await Assert.That(second.IsFrozen).IsTrue();
        await Assert.That(owner.GetValue(FallbackOwner.ValueProperty)).IsSameReferenceAs(second);
    }

    /// <summary>Observed affine fallback values participate in feasibility even without native storage.</summary>
    /// <param name="dependencyObject">Whether the fallback also has dependency-property storage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObservedFallbackRejectsDispatcherAffinity(bool dependencyObject)
    {
        var value = dependencyObject ? (object)new DependencyObject() : new AffineValue();
        var owner = new FallbackOwner(value);
        _ = owner.GetValue(FallbackOwner.ValueProperty);

        var canFreeze = owner.CanFreeze;

        await Assert.That(canFreeze).IsFalse();
        await Assert.That(() => owner.Freeze()).Throws<InvalidOperationException>();
    }

    /// <summary>Provides an RPF getter-backed fallback without native effective-value storage.</summary>
    /// <param name="value">The initial fallback instance.</param>
    private sealed class FallbackOwner(object value) : Freezable
    {
        /// <summary>Identifies the getter-backed property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(FallbackOwner));

        /// <summary>Stores the currently supplied fallback.</summary>
        private object _value = value;

        /// <summary>Replaces the fallback without rereading its property.</summary>
        /// <param name="replacement">The current fallback value.</param>
        internal void Replace(object replacement)
        {
            WritePreamble();
            _value = replacement;
            WritePostscript();
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FallbackOwner(_value);

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty) =>
            ReferenceEquals(dependencyProperty, ValueProperty) ? _value : base.ResolveFallbackValue(dependencyProperty);
    }

    /// <summary>Exposes a callback only from the virtual feasibility hook.</summary>
    private sealed class CheckingNode : Freezable
    {
        /// <summary>Gets or sets the feasibility callback.</summary>
        internal Func<bool>? OnCheck { get; set; }

        /// <summary>Gets the number of feasibility hooks.</summary>
        internal int CheckCalls { get; private set; }

        /// <summary>Gets the number of actual preparation hooks.</summary>
        internal int PreparationCalls { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CheckingNode();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                CheckCalls++;
                return OnCheck?.Invoke() ?? true;
            }

            PreparationCalls++;
            return true;
        }
    }

    /// <summary>A thread-affine value without dependency-property storage.</summary>
    private sealed class AffineValue : DispatcherObject;

    /// <summary>A freeze graph with three ordered child properties and a boxed value.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>Identifies the first child.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.Register(nameof(First), typeof(Node), typeof(Node));

        /// <summary>Identifies the middle child.</summary>
        internal static readonly DependencyProperty MiddleProperty = DependencyProperty.Register(nameof(Middle), typeof(Node), typeof(Node));

        /// <summary>Identifies the final child.</summary>
        internal static readonly DependencyProperty LastProperty = DependencyProperty.Register(
            nameof(Last),
            typeof(Node),
            typeof(Node),
            new(null, static (owner, _) => ((Node)owner).LastNotifications++));

        /// <summary>Identifies the boxed value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(Node));

        /// <summary>Gets or sets the first child.</summary>
        internal Node? First { get => (Node?)GetValue(FirstProperty); set => SetValue(FirstProperty, value); }

        /// <summary>Gets or sets the middle child.</summary>
        internal Node? Middle { get => (Node?)GetValue(MiddleProperty); set => SetValue(MiddleProperty, value); }

        /// <summary>Gets or sets the final child.</summary>
        internal Node? Last { get => (Node?)GetValue(LastProperty); set => SetValue(LastProperty, value); }

        /// <summary>Gets or sets the boxed value.</summary>
        internal object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets the callback run by the actual freeze hook.</summary>
        internal Action? Preparing { get; set; }

        /// <summary>Gets the number of checks performed.</summary>
        internal int CheckCalls { get; private set; }

        /// <summary>Gets the number of change hooks invoked.</summary>
        internal int ChangeCalls { get; private set; }

        /// <summary>Gets the number of final-child metadata notifications.</summary>
        internal int LastNotifications { get; private set; }

        /// <summary>Exposes the protected feasibility helper.</summary>
        /// <param name="child">The node to check.</param>
        /// <returns>Whether the helper accepts it.</returns>
        internal static bool Check(Freezable child) => Freeze(child, isChecking: true);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                CheckCalls++;
            }

            var result = base.FreezeCore(isChecking);
            if (!isChecking)
            {
                Preparing?.Invoke();
            }

            return result;
        }

        /// <inheritdoc/>
        protected override void OnChanged() => ChangeCalls++;
    }
}
