// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Preserves authoritative derived Border enumeration and independent visual fallback.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>Derived membership outranks exact-type shortcuts and survives iterator/disposal failure.</summary>
    /// <param name="failIterator">Whether the real iterator and its Dispose both throw after one member.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DerivedBorderUsesCustomLogicalMembersWithoutConsultingVirtualChild(bool failIterator)
    {
        const int InitialValue = 17;
        const int UpdatedValue = 42;
        var owner = new EnumerableBorder();
        var run = new CountingRun();
        var fallback = new CountingFallback();
        owner.AttachContent(run, fallback);
        owner.SetValue(CountingRun.ProbeProperty, InitialValue);
        run.CoerceValue(CountingRun.ProbeProperty);
        fallback.CoerceValue(CountingRun.ProbeProperty);
        var materialized = BothInheritedValuesMatch(run, fallback, InitialValue);
        var runBefore = run.Coercions;
        var fallbackBefore = fallback.Coercions;
        var first = new InvalidOperationException("logical-iteration-first");
        if (failIterator)
        {
            owner.MoveFailure = first;
            owner.DisposeFailure = new InvalidOperationException("logical-dispose-second");
        }

        var observed = Capture(() => owner.SetValue(CountingRun.ProbeProperty, UpdatedValue));
        var refreshed = run.Coercions > runBefore && fallback.Coercions > fallbackBefore;
        var values = BothInheritedValuesMatch(run, fallback, UpdatedValue);
        var error = failIterator ? ReferenceEquals(observed, first) : observed is null;
        var parents = MatchesDerivedBorderParents(owner, run, fallback);
        await Assert.That(materialized && refreshed && values && error && parents).IsTrue();
        await Assert.That(owner.ChildGetterCalls == 0 && owner.Disposals > 0).IsTrue();
    }

    /// <summary>Reads both independently materialized inherited values at the original observation point.</summary>
    /// <param name="run">The actual logical text member.</param>
    /// <param name="fallback">The actual visual-only member.</param>
    /// <param name="expected">The independently requested inherited value.</param>
    /// <returns>Whether both observed effective values match.</returns>
    private static bool BothInheritedValuesMatch(CountingRun run, CountingFallback fallback, int expected) =>
        (int)run.GetValue(CountingRun.ProbeProperty)! == expected && (int)fallback.GetValue(CountingRun.ProbeProperty)! == expected;

    /// <summary>Checks independent logical and fallback ownership without changing observation order.</summary>
    /// <param name="owner">The actual derived owner.</param>
    /// <param name="run">The actual logical text member.</param>
    /// <param name="fallback">The actual visual-only member.</param>
    /// <returns>Whether all parent routes remain authoritative.</returns>
    private static bool MatchesDerivedBorderParents(EnumerableBorder owner, CountingRun run, CountingFallback fallback) =>
        ReferenceEquals(run.Parent, owner) && fallback.Parent is null && ReferenceEquals(fallback.VisualParent, owner);

    /// <summary>Supplies custom text storage while retaining an independent visual-only route.</summary>
    private sealed class EnumerableBorder : Border
    {
        /// <summary>Stores actual authoritative logical content.</summary>
        private CountingRun? _content;

        /// <inheritdoc/>
        public override UIElement Child
        {
            get
            {
                ChildGetterCalls++;
                throw new InvalidOperationException("The custom logical model does not use Child.");
            }

            set => base.Child = value;
        }

        /// <summary>Gets or sets a real enumeration error armed after all setup.</summary>
        internal Exception? MoveFailure { get; set; }

        /// <summary>Gets or sets a distinct real cleanup error.</summary>
        internal Exception? DisposeFailure { get; set; }

        /// <summary>Gets actual iterator cleanup calls.</summary>
        internal int Disposals { get; private set; }

        /// <summary>Gets accidental calls to the unrelated virtual content getter.</summary>
        internal int ChildGetterCalls { get; private set; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => new ContentIterator(this);

        /// <summary>Publishes derived logical storage and a separate actual visual child.</summary>
        /// <param name="content">The logical text member.</param>
        /// <param name="fallback">The visual-only fallback child.</param>
        internal void AttachContent(CountingRun content, CountingFallback fallback)
        {
            _content = content;
            AddLogicalChild(content);
            AttachVisual(fallback);
        }

        /// <summary>Captures a real prefix before independent MoveNext and Dispose failures.</summary>
        /// <param name="owner">The actual custom logical content owner.</param>
        private sealed class ContentIterator(EnumerableBorder owner) : IEnumerator, IDisposable
        {
            /// <summary>Tracks whether the authoritative prefix has been offered.</summary>
            private bool _moved;

            /// <inheritdoc/>
            public object Current => owner._content!;

            /// <inheritdoc/>
            public bool MoveNext()
            {
                if (_moved)
                {
                    if (owner.MoveFailure is { } failure)
                    {
                        throw failure;
                    }

                    return false;
                }

                _moved = true;
                return owner._content is not null;
            }

            /// <inheritdoc/>
            public void Reset() => throw new NotSupportedException();

            /// <inheritdoc/>
            [System.Diagnostics.CodeAnalysis.SuppressMessage(
                "Reliability",
                "SST1485",
                Justification = "Deliberate iterator cleanup fault injection verifies first-error identity and independent visual fallback progress.")]
            public void Dispose()
            {
                owner.Disposals++;
                if (owner.DisposeFailure is not { } failure)
                {
                    return;
                }

                throw failure;
            }
        }
    }

    /// <summary>Counts actual visual-fallback inherited work before the final GetValue.</summary>
    private sealed class CountingFallback : FrameworkElement
    {
        /// <summary>Gets the real inherited coercion count.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Records only the public property's actual coercion callback.</summary>
        internal void RecordCoercion() => Coercions++;
    }
}
