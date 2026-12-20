// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Supplies separately counted canonical, legacy and child layout callbacks.</summary>
public sealed partial class HeaderedLayoutDispatchTests
{
    /// <summary>The bounded physical-thread wait.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The two passes required by first item realization.</summary>
    private const int PairCount = 2;

    /// <summary>The no-base result's independently centered offset.</summary>
    private const int CenteredOffset = 31;

    /// <summary>The available extent.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The nonzero allocated slot.</summary>
    private static readonly Rect Final = new(2, 3, 100, 80);

    /// <summary>The application's independent returned extent.</summary>
    private static readonly Size CustomSize = new(42, 24);

    /// <summary>The ordinary header extent.</summary>
    private static readonly Size HeaderSize = new(12, 12);

    /// <summary>The ordinary item extent.</summary>
    private static readonly Size ItemSize = new(30, 20);

    /// <summary>The default combined extent.</summary>
    private static readonly Size CombinedSize = new(30, 32);

    /// <summary>Runs one explicitly requested pass.</summary>
    /// <param name="owner">The owner to lay out.</param>
    private static void Layout(UIElement owner)
    {
        owner.Measure(Available);
        owner.Arrange(Final);
    }

    /// <summary>Tests both real layout caches.</summary>
    /// <param name="owner">The owner to inspect.</param>
    /// <returns>Whether both caches are current.</returns>
    private static bool IsSettled(UIElement owner) => owner.IsMeasureValid && owner.IsArrangeValid;

    /// <summary>Creates actual generated item content alongside a real header.</summary>
    /// <returns>The owner with a local data template.</returns>
    private static Probe GeneratedOwner() => new()
    {
        Header = new Leaf(HeaderSize),
        ItemTemplate = new() { Factory = static _ => new Leaf(ItemSize) },
    };

    /// <summary>Records canonical calls without adding protected product-owned slots.</summary>
    private class Probe : HeaderedItemsControl
    {
        /// <summary>Initializes a new instance of the <see cref="Probe"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public Probe() => OverridesDefaultStyle = true;

        /// <summary>Gets or sets whether the application requests default header layout.</summary>
        public bool Forward { get; set; } = true;

        /// <summary>Gets actual canonical measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual canonical arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets the header's measure count at first canonical entry.</summary>
        public int HeaderMeasuresAtEntry { get; private set; }

        /// <summary>Gets or sets the one-shot application callback before base work.</summary>
        public Action? MeasureEntry { get; set; }

        /// <summary>Gets the real item host while the default hosts are attached.</summary>
        public StackPanel Host => (StackPanel)VisualChildren[0];

        /// <summary>Gets the retained default header presenter.</summary>
        public ContentPresenter Presenter => (ContentPresenter)VisualChildren[1];

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            if (Measures == 1)
            {
                HeaderMeasuresAtEntry = Header is Leaf leaf ? leaf.Measures : 0;
            }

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
    }

    /// <summary>Confirms the existing legacy Core extension still runs once per requested pass.</summary>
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

    /// <summary>Isolates Selector's already-correct inherited canonical route.</summary>
    private sealed class SelectorProbe : Selector
    {
        /// <summary>Initializes a new instance of the <see cref="SelectorProbe"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public SelectorProbe() => OverridesDefaultStyle = true;

        /// <summary>Gets actual measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the canonical inherited Control parameter name.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the canonical inherited Control parameter name.")]
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>Counts actual child layout independently from its owner.</summary>
    /// <param name="extent">The independently requested extent.</param>
    private sealed class Leaf(Size extent) : FrameworkElement
    {
        /// <summary>Gets actual measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets or sets a one-shot real child measurement callback.</summary>
        public Action? MeasureEntry { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            var entry = MeasureEntry;
            MeasureEntry = null;
            entry?.Invoke();
            return extent;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return finalSize;
        }
    }
}
