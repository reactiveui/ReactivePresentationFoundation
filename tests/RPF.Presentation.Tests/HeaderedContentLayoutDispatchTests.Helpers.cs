// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Supplies real canonical, legacy and composed child observations.</summary>
public sealed partial class HeaderedContentLayoutDispatchTests
{
    /// <summary>The bounded physical-thread wait.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The centered offset for the independent42×24 replacement.</summary>
    private const int CenteredOffset = 31;

    /// <summary>The observed measurement passes during initial template attachment.</summary>
    private const int TemplateMeasurePasses = 2;

    /// <summary>The opposite outer edges contributing margin to each dimension.</summary>
    private const int MarginSides = 2;

    /// <summary>The available extent.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The nonzero allocated slot.</summary>
    private static readonly Rect Final = new(2, 3, 100, 80);

    /// <summary>The independently returned replacement size.</summary>
    private static readonly Size CustomSize = new(42, 24);

    /// <summary>The retained header extent.</summary>
    private static readonly Size HeaderSize = new(12, 12);

    /// <summary>The retained content extent.</summary>
    private static readonly Size ContentSize = new(30, 20);

    /// <summary>The composed header-above-content extent.</summary>
    private static readonly Size CombinedSize = new(30, 32);

    /// <summary>Runs one explicitly requested layout.</summary>
    /// <param name="owner">The real owner.</param>
    private static void Layout(UIElement owner)
    {
        owner.Measure(Available);
        owner.Arrange(Final);
    }

    /// <summary>Inspects the two real cache flags.</summary>
    /// <param name="owner">The real owner.</param>
    /// <returns>Whether both caches are current.</returns>
    private static bool IsSettled(UIElement owner) => owner.IsMeasureValid && owner.IsArrangeValid;

    /// <summary>Creates an owner with actual generated content for lifetime controls.</summary>
    /// <returns>The new composed owner.</returns>
    private static Probe GeneratedOwner() => new()
    {
        Header = new Leaf(HeaderSize),
        ContentTemplate = new() { Factory = static _ => new Leaf(ContentSize) },
        Content = new(),
    };

    /// <summary>Counts inherited canonical entries before any default header/content work.</summary>
    private class Probe : HeaderedContentControl
    {
        /// <summary>Initializes a new instance of the <see cref="Probe"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public Probe() => OverridesDefaultStyle = true;

        /// <summary>Gets or sets whether callbacks request current default presentation.</summary>
        public bool Forward { get; set; } = true;

        /// <summary>Gets canonical measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets canonical arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets header measurements at first canonical entry.</summary>
        public int HeaderMeasuresAtEntry { get; private set; }

        /// <summary>Gets or sets one application mutation before base forwarding.</summary>
        public Action? MeasureEntry { get; set; }

        /// <summary>Gets the actual default header presenter while attached.</summary>
        public ContentPresenter HeaderHost => (ContentPresenter)VisualChildren[0];

        /// <summary>Gets the actual default content presenter while attached.</summary>
        public ContentPresenter ContentHost => (ContentPresenter)VisualChildren[1];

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

    /// <summary>Retains independently counted old Core extensions without bypassing canonical callbacks.</summary>
    private sealed class LegacyProbe : Probe
    {
        /// <summary>Gets old Core measurement entries.</summary>
        public int CoreMeasures { get; private set; }

        /// <summary>Gets old Core arrangement entries.</summary>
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

    /// <summary>Counts real child calls independently of the owner.</summary>
    /// <param name="extent">The child request.</param>
    private sealed class Leaf(Size extent) : FrameworkElement
    {
        /// <summary>Gets real measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets real arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets or sets a one-shot child measurement callback.</summary>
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
