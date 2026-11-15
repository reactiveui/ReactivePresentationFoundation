// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGroupsPanel.cs.
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Lays out the groups of a ribbon tab in a row, and resizes the groups so that they fit the width available.</summary>
public partial class RibbonGroupsPanel : StackPanel, ISupportStarLayout
{
    /// <summary>Identifies the <see cref="IsStarLayoutPass"/> dependency property.</summary>
    public static readonly DependencyProperty IsStarLayoutPassProperty;

    /// <summary>Stores the key that writes the <see cref="IsStarLayoutPass"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsStarLayoutPassPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsStarLayoutPass), typeof(bool), typeof(RibbonGroupsPanel), new FrameworkPropertyMetadata(false));

    /// <summary>The providers of the groups that take a share of the width left over.</summary>
    private readonly WeakHashSet<IProvideStarLayoutInfo> _registeredStarLayoutProviders = new();

    /// <summary>The width each group had before it changed, by group, until the change is processed.</summary>
    private readonly WeakDictionary<RibbonGroup, double> _changedWidthGroups = new();

    /// <summary>The space that was left over by the previous layout pass.</summary>
    private double _cachedRemainingSpace;

    /// <summary>The space that is needed before the next group is increased, or not a number when it is not known.</summary>
    private double _nextGroupIncreaseWidth = double.NaN;

    /// <summary>The number of children of the previous layout pass.</summary>
    private int _cachedChildCount;

    /// <summary>Whether a processing of the changed widths of the groups is waiting to run.</summary>
    private bool _processGroupWidthChangeQueued;

    /// <summary>Initializes static members of the <see cref="RibbonGroupsPanel"/> class.</summary>
    static RibbonGroupsPanel()
    {
        IsStarLayoutPassProperty = IsStarLayoutPassPropertyKey.DependencyProperty;
        OrientationProperty.OverrideMetadata(typeof(RibbonGroupsPanel), new FrameworkPropertyMetadata(Orientation.Horizontal, null, CoerceOrientation));
    }

    /// <summary>Gets a value indicating whether the panel is measuring the groups with the width allocated to their star sized columns.</summary>
    public bool IsStarLayoutPass
    {
        get => (bool)GetValue(IsStarLayoutPassProperty);
        private set => SetValue(IsStarLayoutPassPropertyKey, value);
    }

    /// <summary>Gets the tab the panel shows the groups of, or null. WPF finds it through the templated parent of the items presenter; the host panel of RPF has none.</summary>
    private RibbonTab ParentRibbonTab => ItemsControl.GetItemsOwner(this) as RibbonTab;

    /// <summary>Registers a group that takes a share of the width left over.</summary>
    /// <param name="starLayoutInfoProvider">The provider.</param>
    /// <exception cref="ArgumentNullException">The provider is null.</exception>
    /// <exception cref="ArgumentException">The provider is not an <see cref="IProvideStarLayoutInfo"/>.</exception>
    public void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)
    {
        var provider = GetProvider(starLayoutInfoProvider);
        if (!_registeredStarLayoutProviders.Add(provider))
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Removes a group that was registered for star layout.</summary>
    /// <param name="starLayoutInfoProvider">The provider.</param>
    /// <exception cref="ArgumentNullException">The provider is null.</exception>
    /// <exception cref="ArgumentException">The provider is not an <see cref="IProvideStarLayoutInfo"/>.</exception>
    public void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)
    {
        var provider = GetProvider(starLayoutInfoProvider);
        if (!_registeredStarLayoutProviders.Remove(provider))
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Measures the next layout pass without the sizes of the groups it cached.</summary>
    internal void InvalidateCachedMeasure()
    {
        _cachedRemainingSpace = 0.0;
        InvalidateMeasure();
    }

    /// <summary>Notes that a group changed its width, and measures again later when it did.</summary>
    /// <param name="group">The group.</param>
    /// <param name="originalWidth">The width of the group before the change.</param>
    internal void OnChildGroupRenderSizeChanged(RibbonGroup group, double originalWidth)
    {
        if (!_changedWidthGroups.ContainsKey(group))
        {
            _changedWidthGroups.Set(group, originalWidth);
        }

        if (_processGroupWidthChangeQueued)
        {
            return;
        }

        _processGroupWidthChangeQueued = true;
        _ = Dispatcher.InvokeAsync(ProcessChangedWidthGroups, DispatcherPriority.Input);
    }

    /// <summary>Measures the groups, and resizes them: groups grow while space is left over, and shrink while the space is not enough.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the groups need.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var ribbonTab = ParentRibbonTab;
        var desiredSize = BasicMeasure(availableSize, out var remainingSpace);
        if (InternalChildren.Count != _cachedChildCount)
        {
            ResetNextIncreaseGroupCache();
            _cachedChildCount = InternalChildren.Count;
        }

        // A pixel less than what is left over protects against aggregated errors of the doubles and looks better.
        if (DoubleUtil.GreaterThan(remainingSpace, 0.0))
        {
            remainingSpace = Math.Max(0.0, remainingSpace - 1.0);
        }

        if (HasSpaceChanged(remainingSpace))
        {
            if (ribbonTab is not null)
            {
                desiredSize = ResizeGroups(availableSize, desiredSize, ribbonTab, ref remainingSpace);
            }
        }
        else if (DoubleUtil.GreaterThan(remainingSpace, 0.0))
        {
            desiredSize = StarMeasure(availableSize, desiredSize, ribbonTab, ref remainingSpace);
        }

        _cachedRemainingSpace = remainingSpace;
        return desiredSize;
    }

    /// <summary>Keeps the panel horizontal.</summary>
    /// <param name="d">The panel.</param>
    /// <param name="baseValue">The orientation that was set.</param>
    /// <returns>Always <see cref="Orientation.Horizontal"/>.</returns>
    private static object CoerceOrientation(DependencyObject d, object baseValue) => Orientation.Horizontal;

    /// <summary>Gets the provider of a star layout registration.</summary>
    /// <param name="starLayoutInfoProvider">The provider that was passed.</param>
    /// <returns>The provider as the interface that describes the columns.</returns>
    private static IProvideStarLayoutInfo GetProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)
    {
        ArgumentNullException.ThrowIfNull(starLayoutInfoProvider);
        return starLayoutInfoProvider as IProvideStarLayoutInfo
            ?? throw new ArgumentException(RibbonStrings.RibbonGroupsPanelInvalidRegistrationParameter, nameof(starLayoutInfoProvider));
    }

    /// <summary>Tells whether the space that is left over changed in a way that asks for a group to be resized.</summary>
    /// <param name="remainingSpace">The space that is left over.</param>
    /// <returns>Whether the space was not negative and shrank or grew, or was negative and is positive.</returns>
    private bool HasSpaceChanged(double remainingSpace) =>
        (DoubleUtil.GreaterThanOrClose(_cachedRemainingSpace, 0.0) && (DoubleUtil.LessThan(remainingSpace, 0.0) || DoubleUtil.GreaterThan(remainingSpace, _cachedRemainingSpace)))
        || (DoubleUtil.LessThan(_cachedRemainingSpace, 0.0) && DoubleUtil.GreaterThan(remainingSpace, 0.0));

    /// <summary>Forgets that the next group needs more space than what is left over.</summary>
    private void ResetNextIncreaseGroupCache() => _nextGroupIncreaseWidth = double.NaN;

    /// <summary>Measures again when a group is wider or narrower than before.</summary>
    private void ProcessChangedWidthGroups()
    {
        foreach (var invalidGroup in _changedWidthGroups.Keys)
        {
            if (!_changedWidthGroups.TryGetValue(invalidGroup, out var originalRenderWidth) || DoubleUtil.AreClose(originalRenderWidth, invalidGroup.ActualWidth))
            {
                continue;
            }

            // A real change of the width of a group makes what was cached about the next group obsolete.
            ResetNextIncreaseGroupCache();
            InvalidateMeasure();
            break;
        }

        _changedWidthGroups.Clear();
        _processGroupWidthChangeQueued = false;
    }

    /// <summary>Gets the sum of the desired widths of the groups.</summary>
    /// <returns>The width.</returns>
    private double GetChildrenTotalWidth()
    {
        var result = 0.0;
        foreach (UIElement child in Children)
        {
            result += child.DesiredSize.Width;
        }

        return result;
    }

    /// <summary>Lets the groups prepare for a layout pass.</summary>
    private void InitializeLayoutOnStars()
    {
        foreach (var starProvider in _registeredStarLayoutProviders)
        {
            starProvider.OnInitializeLayout();
        }
    }

    /// <summary>Measures the groups without sharing out the space that is left over: star sized columns get the least space they can have.</summary>
    /// <param name="constraint">The space available to the panel.</param>
    /// <param name="remainingSpace">The space that is left over.</param>
    /// <returns>The size the groups need.</returns>
    private Size BasicMeasure(Size constraint, out double remainingSpace)
    {
        InitializeLayoutOnStars();
        var desiredSize = base.MeasureOverride(constraint);
        remainingSpace = constraint.Width - GetChildrenTotalWidth();
        return desiredSize;
    }

    /// <summary>Measures the groups again with the space that is left over shared out among their star sized columns.</summary>
    /// <param name="constraint">The space available to the panel.</param>
    /// <param name="originalDesiredSize">The size the groups needed before.</param>
    /// <param name="ribbonTab">The tab, which tells which group grows next.</param>
    /// <param name="remainingSpace">The space that is left over, less what the stars took.</param>
    /// <returns>The size the groups need.</returns>
    private Size StarMeasure(Size constraint, Size originalDesiredSize, RibbonTab ribbonTab, ref double remainingSpace)
    {
        var desiredSize = originalDesiredSize;
        var nextRibbonGroup = ribbonTab?.GetNextIncreaseSizeGroup();
        var newRemainingSpace = AllocateStarValues(nextRibbonGroup, remainingSpace);
        if (DoubleUtil.AreClose(remainingSpace, newRemainingSpace))
        {
            return desiredSize;
        }

        IsStarLayoutPass = true;
        InitializeLayoutOnStars();
        desiredSize = base.MeasureOverride(constraint);
        IsStarLayoutPass = false;
        remainingSpace = newRemainingSpace;
        return desiredSize;
    }
}
