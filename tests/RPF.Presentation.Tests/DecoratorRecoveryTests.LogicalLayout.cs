// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks derived logical enumeration and canonical/legacy layout dispatch.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>The two distinct Current reads preserved by the custom iterator contract.</summary>
    private const int ExpectedCurrentReads = 2;

    /// <summary>The two decoration edges per layout axis.</summary>
    private const int SidesPerAxis = 2;

    /// <summary>Custom logical membership must keep its historical two-Current read behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignElementThenOwnedTextCurrentStillRefreshesMaterializedInheritance()
    {
        const int InitialValue = 17;
        const int UpdatedValue = 42;
        var owner = new CurrentDecorator();
        var foreignOwner = new PreownedDecorator();
        var foreign = new FrameworkElement();
        foreignOwner.AdoptLogically(foreign);
        foreignOwner.AttachRaw(foreign);
        var foreignPrepared = ReferenceEquals(foreign.Parent, foreignOwner) && ReferenceEquals(foreign.VisualParent, foreignOwner);
        var run = new CountingRun();
        owner.SetValue(CountingRun.ProbeProperty, InitialValue);
        owner.AttachContent(run, foreign);
        run.CoerceValue(CountingRun.ProbeProperty);
        var materialized = (int)run.GetValue(CountingRun.ProbeProperty)! == InitialValue;
        var before = run.Coercions;
        owner.SetValue(CountingRun.ProbeProperty, UpdatedValue);
        var refreshedBeforeRead = run.Coercions > before;
        var value = (int)run.GetValue(CountingRun.ProbeProperty)!;
        var ownership = ReferenceEquals(run.Parent, owner) && ReferenceEquals(foreign.Parent, foreignOwner);
        await Assert.That(foreignPrepared).IsTrue();
        await Assert.That(materialized).IsTrue();
        await Assert.That(refreshedBeforeRead).IsTrue();
        await Assert.That(value).IsEqualTo(UpdatedValue);
        await Assert.That(ownership).IsTrue();
        await Assert.That(owner.CurrentReads >= ExpectedCurrentReads && owner.Disposals > 0).IsTrue();
    }

    /// <summary>Canonical Border overrides run through the inherited framework bridge once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedBorderCanonicalLayoutOverridesAreDispatched()
    {
        var border = new CanonicalLayoutBorder { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        border.Measure(Available);
        border.Arrange(Bounds);
        var desired = border.DesiredSize;
        var calls = border.Measures == 1 && border.Arranges == 1;
        var returned = border.RenderSize == CanonicalLayoutBorder.ArrangedResult;
        var aligned = border.Bounds == AlignedBounds(CanonicalLayoutBorder.ArrangedResult);
        await Assert.That(calls && desired == CanonicalLayoutBorder.Result && returned && aligned).IsTrue();
    }

    /// <summary>Existing RPF Core overrides retain one call and the real Border child layout.</summary>
    /// <param name="smallerReturn">Whether the canonical hook returns less than its allocated slot.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LegacyBorderCoreOverridesStillReachOneChildLayout(bool smallerReturn)
    {
        const double Padding = 2;
        var child = new LayoutChild();
        var border = new LegacyLayoutBorder
        {
            Child = child,
            Padding = new(Padding),
            ReturnSmaller = smallerReturn,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        border.Measure(Available);
        border.Arrange(Bounds);
        var measured = border.Measures == 1 && border.Arranges == 1 && child.Measures == 1 && child.Arranges == 1;
        var size = border.DesiredSize == new Size(LayoutChild.Result.Width + (Padding * SidesPerAxis), LayoutChild.Result.Height + (Padding * SidesPerAxis));
        var returned = !smallerReturn || (border.RenderSize == LegacyLayoutBorder.SmallerResult && border.Bounds == AlignedBounds(LegacyLayoutBorder.SmallerResult));
        await Assert.That(measured && size && returned).IsTrue();
    }

    /// <summary>Computes the independently expected right/bottom aligned final rectangle.</summary>
    /// <param name="size">The actual override result.</param>
    /// <returns>The public parent-slot alignment.</returns>
    private static Rect AlignedBounds(Size size) => new(Bounds.Width - size.Width, Bounds.Height - size.Height, size.Width, size.Height);

    /// <summary>Owns text independently of the visual content slot and supplies a stateful Current.</summary>
    private sealed class CurrentDecorator : Decorator
    {
        /// <summary>Stores actual logical text membership.</summary>
        private CountingRun? _run;

        /// <summary>Stores a foreign first Current result.</summary>
        private FrameworkElement? _foreign;

        /// <summary>Gets the number of actual Current reads.</summary>
        internal int CurrentReads { get; private set; }

        /// <summary>Gets the count of actual iterator disposals.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => new CurrentIterator(this);

        /// <summary>Commits derived content before logical callbacks.</summary>
        /// <param name="run">The independently stored text member.</param>
        /// <param name="foreign">The first, nonmember Current result.</param>
        internal void AttachContent(CountingRun run, FrameworkElement foreign)
        {
            _run = run;
            _foreign = foreign;
            AddLogicalChild(run);
        }

        /// <summary>Returns different real objects on the two historical Current reads.</summary>
        /// <param name="owner">The actual derived logical content owner.</param>
        private sealed class CurrentIterator(CurrentDecorator owner) : IEnumerator, IDisposable
        {
            /// <summary>Tracks whether the one entry was offered.</summary>
            private bool _moved;

            /// <summary>Tracks Current reads within this fresh snapshot.</summary>
            private int _reads;

            /// <inheritdoc/>
            public object Current
            {
                get
                {
                    var reads = AdvanceCurrentRead();
                    owner.CurrentReads++;
                    return reads == 1 ? owner._foreign! : owner._run!;
                }
            }

            /// <inheritdoc/>
            public bool MoveNext()
            {
                if (_moved || owner._run is null)
                {
                    return false;
                }

                _moved = true;
                return true;
            }

            /// <inheritdoc/>
            public void Reset() => throw new NotSupportedException();

            /// <inheritdoc/>
            public void Dispose() => owner.Disposals++;

            /// <summary>Advances observable iterator state outside the unrelated object-typed property backing field.</summary>
            /// <returns>The actual Current read number.</returns>
            private int AdvanceCurrentRead()
            {
                _reads++;
                return _reads;
            }
        }
    }

    /// <summary>Counts real inherited coercion without relying on a lazy final GetValue.</summary>
    private sealed class CountingRun : Run
    {
        /// <summary>Identifies the actual inherited materialized probe.</summary>
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "DecoratorRecoveryInheritedValue",
            typeof(int),
            typeof(CountingRun),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Gets the actual coercion count.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Observes the inherited callback without changing its value.</summary>
        /// <param name="target">The actual target.</param>
        /// <param name="value">The actual proposed value.</param>
        /// <returns>The preserved value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            if (target is CountingRun run)
            {
                run.Coercions++;
            }
            else if (target is CountingFallback fallback)
            {
                fallback.RecordCoercion();
            }

            return value;
        }
    }

    /// <summary>Implements an ordinary canonical layout override on Border.</summary>
    private sealed class CanonicalLayoutBorder : Border
    {
        /// <summary>The independently chosen desired size.</summary>
        internal static readonly Size Result = new(13, 17);

        /// <summary>The deliberately smaller actual arrangement result.</summary>
        internal static readonly Size ArrangedResult = new(9, 11);

        /// <summary>Gets the actual measure calls.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets the actual arrange calls.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return Result;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return ArrangedResult;
        }
    }

    /// <summary>Preserves old RPF protected Core extension dispatch.</summary>
    private sealed class LegacyLayoutBorder : Border
    {
        /// <summary>The deliberate returned-size control through a legacy base call.</summary>
        internal static readonly Size SmallerResult = new(1, 2);

        /// <summary>Gets or sets whether canonical arrangement returns less than its offered slot.</summary>
        internal bool ReturnSmaller { get; set; }

        /// <summary>Gets the actual legacy measure calls.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets the actual legacy arrange calls.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return base.MeasureCore(availableSize);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            Arranges++;
            base.ArrangeCore(finalSize);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            var result = base.ArrangeOverride(finalSize);
            return ReturnSmaller ? SmallerResult : result;
        }
    }

    /// <summary>Counts the actual child layout calls through the owner.</summary>
    private sealed class LayoutChild : UIElement
    {
        /// <summary>The independently chosen child size.</summary>
        internal static readonly Size Result = new(3, 5);

        /// <summary>Gets actual measure calls.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets actual arrange calls.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return Result;
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize) => Arranges++;
    }
}
