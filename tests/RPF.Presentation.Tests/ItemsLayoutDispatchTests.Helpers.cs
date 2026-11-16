// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Supplies real canonical callbacks and independently counted item lifecycle work.</summary>
public sealed partial class ItemsLayoutDispatchTests
{
    /// <summary>The bounded physical-thread wait.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The two realized occurrences in the reentry and reset cases.</summary>
    private const int PairCount = 2;

    /// <summary>The centered no-base content's horizontal and vertical position in the nonzero allocation.</summary>
    private const int CenteredOffset = 31;

    /// <summary>The ordinary item extent.</summary>
    private static readonly Size LeafSize = new(17, 19);

    /// <summary>The independent no-base returned extent.</summary>
    private static readonly Size CustomSize = new(42, 24);

    /// <summary>The available owner extent.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The nonzero outer allocation.</summary>
    private static readonly Rect Final = new(2, 3, 100, 80);

    /// <summary>Runs one explicitly requested layout pass.</summary>
    /// <param name="owner">The real owner.</param>
    private static void Layout(UIElement owner)
    {
        owner.Measure(Available);
        owner.Arrange(Final);
    }

    /// <summary>Creates a real data template without involving global text services.</summary>
    /// <returns>The counted owner and its retained template leaves.</returns>
    private static Probe GeneratedOwner()
    {
        var owner = new Probe();
        owner.ItemTemplate = new()
        {
            Factory = _ =>
            {
                var leaf = new Leaf();
                owner.Leaves.Add(leaf);
                return leaf;
            },
        };
        return owner;
    }

    /// <summary>Checks both actual owner caches.</summary>
    /// <param name="owner">The owner to inspect without callbacks.</param>
    /// <returns>Whether both caches are current.</returns>
    private static bool IsSettled(UIElement owner) => owner.IsMeasureValid && owner.IsArrangeValid;

    /// <summary>Records canonical overrides without adding a product-owned protected slot.</summary>
    private class Probe : ItemsControl
    {
        /// <summary>Initializes a new instance of the <see cref="Probe"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public Probe() => OverridesDefaultStyle = true;

        /// <summary>Gets or sets whether the application requests default container layout.</summary>
        public bool Forward { get; set; } = true;

        /// <summary>Gets actual canonical measure entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual canonical arrange entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets actual generated-container creation entries.</summary>
        public int Factories { get; private set; }

        /// <summary>Gets actual preparation entries.</summary>
        public int Prepares { get; private set; }

        /// <summary>Gets actual release entries.</summary>
        public int Clears { get; private set; }

        /// <summary>Gets the physical item host retained by the constructor.</summary>
        public StackPanel Host => (StackPanel)VisualChildren[0];

        /// <summary>Gets the exact template-created leaves.</summary>
        public List<Leaf> Leaves { get; } = [];

        /// <summary>Gets lifecycle ordering independently from the layout counter.</summary>
        public List<string> History { get; } = [];

        /// <summary>Gets or sets a one-shot canonical callback.</summary>
        public Action? MeasureEntry { get; set; }

        /// <summary>Gets or sets a one-shot preparation callback.</summary>
        public Action? PrepareEntry { get; set; }

        /// <summary>Gets or sets the original preparation error.</summary>
        public Exception? PrepareFailure { get; set; }

        /// <summary>Gets or sets the first clear error.</summary>
        public Exception? ClearFailure { get; set; }

        /// <summary>Gets the independent later clear error.</summary>
        public Exception LaterFailure { get; } = new InvalidOperationException("later clear failure");

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            var entry = MeasureEntry;
            MeasureEntry = null;
            entry?.Invoke();
            return Forward ? base.MeasureOverride(constraint) : CustomSize;
        }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return Forward ? base.ArrangeOverride(arrangeBounds) : CustomSize;
        }

        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride()
        {
            Factories++;
            return base.GetContainerForItemOverride();
        }

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            Prepares++;
            History.Add($"prepare:{item}");
            base.PrepareContainerForItemOverride(element, item);
            var entry = PrepareEntry;
            PrepareEntry = null;
            entry?.Invoke();
            if (item is not string value || value != "bad" || PrepareFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            Clears++;
            History.Add($"clear:{item}");
            base.ClearContainerForItemOverride(element, item);
            if (ClearFailure is not { } failure)
            {
                return;
            }

            throw Clears == 1 ? failure : LaterFailure;
        }

        /// <inheritdoc/>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            History.Add($"changed:{e.Action}");
        }
    }

    /// <summary>Certifies retained RPF legacy extension points still forward without recursion.</summary>
    private sealed class LegacyProbe : Probe
    {
        /// <summary>Gets actual legacy measurement entries.</summary>
        public int CoreMeasures { get; private set; }

        /// <summary>Gets actual legacy arrangement entries.</summary>
        public int CoreArranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            CoreMeasures++;
            return base.MeasureCore(availableSize);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            CoreArranges++;
            base.ArrangeCore(finalSize);
        }
    }

    /// <summary>Counts actual child layout independently from owner overrides.</summary>
    private sealed class Leaf : FrameworkElement
    {
        /// <summary>Gets actual child measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual child arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return LeafSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return finalSize;
        }
    }
}
