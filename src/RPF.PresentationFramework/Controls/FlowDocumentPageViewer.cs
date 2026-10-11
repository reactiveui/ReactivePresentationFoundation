// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Displays a flow document one page at a time.</summary>
public partial class FlowDocumentPageViewer : DocumentViewerBase
{
    /// <summary>Identifies the <see cref="Zoom"/> property.</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(DefaultZoom, static (d, _) => ((FlowDocumentPageViewer)d).OnZoomChanged(), static (d, v) => ((FlowDocumentPageViewer)d).CoerceZoom((double)v!)),
        IsPositive);

    /// <summary>Identifies the <see cref="MaxZoom"/> property.</summary>
    public static readonly DependencyProperty MaxZoomProperty = DependencyProperty.Register(
        nameof(MaxZoom),
        typeof(double),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(DefaultMaxZoom, static (d, _) => ((FlowDocumentPageViewer)d).OnZoomRangeChanged(), static (d, v) => Math.Max((double)v!, ((FlowDocumentPageViewer)d).MinZoom)),
        IsPositive);

    /// <summary>Identifies the <see cref="MinZoom"/> property.</summary>
    public static readonly DependencyProperty MinZoomProperty = DependencyProperty.Register(
        nameof(MinZoom),
        typeof(double),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(DefaultMinZoom, static (d, _) => ((FlowDocumentPageViewer)d).OnZoomRangeChanged()),
        IsPositive);

    /// <summary>Identifies the <see cref="ZoomIncrement"/> property.</summary>
    public static readonly DependencyProperty ZoomIncrementProperty = DependencyProperty.Register(
        nameof(ZoomIncrement),
        typeof(double),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(DefaultZoomIncrement),
        IsPositive);

    /// <summary>Identifies the <see cref="SelectionBrush"/> property.</summary>
    public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(
        nameof(SelectionBrush),
        typeof(Brush),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(SystemColors.HighlightBrush, static (d, _) => ((FlowDocumentPageViewer)d).OnSelectionAppearanceChanged()));

    /// <summary>Identifies the <see cref="SelectionOpacity"/> property.</summary>
    public static readonly DependencyProperty SelectionOpacityProperty = DependencyProperty.Register(
        nameof(SelectionOpacity),
        typeof(double),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(DefaultSelectionOpacity, static (d, _) => ((FlowDocumentPageViewer)d).OnSelectionAppearanceChanged()),
        static v => v is double opacity && double.IsFinite(opacity) && opacity is >= 0 and <= 1);

    /// <summary>Identifies the <see cref="IsSelectionActive"/> property.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty = DependencyProperty.Register(
        nameof(IsSelectionActive),
        typeof(bool),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsInactiveSelectionHighlightEnabled"/> property.</summary>
    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty = DependencyProperty.Register(
        nameof(IsInactiveSelectionHighlightEnabled),
        typeof(bool),
        typeof(FlowDocumentPageViewer),
        new FrameworkPropertyMetadata(false, static (d, _) => ((FlowDocumentPageViewer)d).OnSelectionAppearanceChanged()));

    /// <summary>Identifies the <see cref="CanIncreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanIncreaseZoomProperty;

    /// <summary>Identifies the <see cref="CanDecreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanDecreaseZoomProperty;

    /// <summary>Identifies the read-only <see cref="CanIncreaseZoom"/> property.</summary>
    protected static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey;

    /// <summary>Identifies the read-only <see cref="CanDecreaseZoom"/> property.</summary>
    protected static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey;

    /// <summary>Stores the default zoom percentage.</summary>
    private const double DefaultZoom = 100.0;

    /// <summary>Stores the default largest zoom percentage.</summary>
    private const double DefaultMaxZoom = 200.0;

    /// <summary>Stores the default smallest zoom percentage.</summary>
    private const double DefaultMinZoom = 80.0;

    /// <summary>Stores the default zoom step.</summary>
    private const double DefaultZoomIncrement = 10.0;

    /// <summary>Stores the default selection opacity.</summary>
    private const double DefaultSelectionOpacity = 0.4;

    /// <summary>Stores the percentage base.</summary>
    private const double Percent = 100.0;

    /// <summary>Initializes static members of the <see cref="FlowDocumentPageViewer"/> class.</summary>
    static FlowDocumentPageViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentPageViewer),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentPageViewer")));
        CanIncreaseZoomPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanIncreaseZoom), typeof(bool), typeof(FlowDocumentPageViewer), new FrameworkPropertyMetadata(true));
        CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;
        CanDecreaseZoomPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanDecreaseZoom), typeof(bool), typeof(FlowDocumentPageViewer), new FrameworkPropertyMetadata(true));
        CanDecreaseZoomProperty = CanDecreaseZoomPropertyKey.DependencyProperty;
        Bind(NavigationCommands.IncreaseZoom, static v => v.OnIncreaseZoomCommand(), static v => v.CanIncreaseZoom);
        Bind(NavigationCommands.DecreaseZoom, static v => v.OnDecreaseZoomCommand(), static v => v.CanDecreaseZoom);
        Bind(ApplicationCommands.Find, static v => v.OnFindCommand(), static v => v.FindController.CanShow);
        RegisterSelectionCommands();
    }

    /// <summary>Gets or sets the zoom percentage.</summary>
    public double Zoom { get => (double)GetValue(ZoomProperty)!; set => SetValue(ZoomProperty, value); }

    /// <summary>Gets or sets the largest permitted zoom percentage.</summary>
    public double MaxZoom { get => (double)GetValue(MaxZoomProperty)!; set => SetValue(MaxZoomProperty, value); }

    /// <summary>Gets or sets the smallest permitted zoom percentage.</summary>
    public double MinZoom { get => (double)GetValue(MinZoomProperty)!; set => SetValue(MinZoomProperty, value); }

    /// <summary>Gets or sets the amount by which one zoom step changes the zoom.</summary>
    public double ZoomIncrement { get => (double)GetValue(ZoomIncrementProperty)!; set => SetValue(ZoomIncrementProperty, value); }

    /// <summary>Gets or sets the brush of the selection.</summary>
    public Brush? SelectionBrush { get => (Brush?)GetValue(SelectionBrushProperty); set => SetValue(SelectionBrushProperty, value); }

    /// <summary>Gets or sets the opacity of the selection.</summary>
    public double SelectionOpacity { get => (double)GetValue(SelectionOpacityProperty)!; set => SetValue(SelectionOpacityProperty, value); }

    /// <summary>Gets a value indicating whether the selection is active.</summary>
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty)!;

    /// <summary>Gets or sets a value indicating whether an inactive selection stays highlighted.</summary>
    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty)!;
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }

    /// <summary>Gets a value indicating whether the zoom can increase.</summary>
    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty)!;

    /// <summary>Gets a value indicating whether the zoom can decrease.</summary>
    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty)!;

    /// <summary>Increases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void IncreaseZoom() => OnIncreaseZoomCommand();

    /// <summary>Decreases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void DecreaseZoom() => OnDecreaseZoomCommand();

    /// <summary>Shows the find tool bar, or hides it; this is the Find command.</summary>
    public void Find() => OnFindCommand();

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new FlowDocumentPageViewerAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnPageViewsChanged()
    {
        _contentPosition = null;
        ApplyZoom(PageViews);
        base.OnPageViewsChanged();
    }

    /// <summary>Handles the IncreaseZoom command.</summary>
    protected virtual void OnIncreaseZoomCommand()
    {
        if (!CanIncreaseZoom)
        {
            return;
        }

        Zoom += ZoomIncrement;
    }

    /// <summary>Handles the DecreaseZoom command.</summary>
    protected virtual void OnDecreaseZoomCommand()
    {
        if (!CanDecreaseZoom)
        {
            return;
        }

        Zoom -= ZoomIncrement;
    }

    /// <inheritdoc/>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnContextMenuOpening(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (HandleFindKey(e))
        {
            e.Handled = true;
            return;
        }

        e.Handled = HandleKey(e.Key, (Keyboard.Modifiers & ModifierKeys.Control) != 0);
    }

    /// <inheritdoc/>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseWheel(e);
        if (e.Handled || (Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        if (e.Delta > 0)
        {
            OnIncreaseZoomCommand();
        }
        else
        {
            OnDecreaseZoomCommand();
        }

        e.Handled = true;
    }

    /// <summary>Gets whether a value is a finite positive double.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsPositive(object? value) => value is double number && double.IsFinite(number) && number > 0;

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="execute">The action.</param>
    /// <param name="canExecute">The enabled test.</param>
    private static void Bind(RoutedCommand command, Action<FlowDocumentPageViewer> execute, Func<FlowDocumentPageViewer, bool> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(FlowDocumentPageViewer),
            new(command, (s, _) => execute((FlowDocumentPageViewer)s), (s, e) => e.CanExecute = canExecute((FlowDocumentPageViewer)s)));

    /// <summary>Clamps the zoom to the permitted range.</summary>
    /// <param name="zoom">The requested zoom.</param>
    /// <returns>The permitted zoom.</returns>
    private double CoerceZoom(double zoom) => Math.Max(MinZoom, Math.Min(MaxZoom, zoom));

    /// <summary>Handles a zoom range change.</summary>
    private void OnZoomRangeChanged()
    {
        CoerceValue(MaxZoomProperty);
        CoerceValue(ZoomProperty);
        UpdateCanZoom();
    }

    /// <summary>Handles a zoom change.</summary>
    private void OnZoomChanged()
    {
        ApplyZoom(PageViews);
        UpdateCanZoom();
        InvalidateMeasure();
    }

    /// <summary>Updates the zoom flags.</summary>
    private void UpdateCanZoom()
    {
        SetValue(CanIncreaseZoomPropertyKey, Zoom < MaxZoom);
        SetValue(CanDecreaseZoomPropertyKey, Zoom > MinZoom);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Applies the zoom to a set of page views.</summary>
    /// <param name="views">The page views.</param>
    private void ApplyZoom(ReadOnlyCollection<DocumentPageView> views)
    {
        var scale = Zoom / Percent;
        for (var i = 0; i < views.Count; i++)
        {
            views[i].SetPageZoom(scale);
        }
    }

    /// <summary>Handles a navigation key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="control">True when Control is held.</param>
    /// <returns>True when the key was used.</returns>
    private bool HandleKey(Key key, bool control)
    {
        Action? action = key switch
        {
            Key.PageUp => OnPreviousPageCommand,
            Key.PageDown => OnNextPageCommand,
            Key.Home when control => OnFirstPageCommand,
            Key.End when control => OnLastPageCommand,
            _ => null,
        };

        action?.Invoke();
        return action is not null;
    }
}
