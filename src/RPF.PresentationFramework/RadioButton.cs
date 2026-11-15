// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Selects one option among buttons sharing a parent or named window group.</summary>
public class RadioButton : Primitives.ToggleButton
{
    /// <summary>Identifies the optional named group.</summary>
    public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(nameof(GroupName), typeof(string), typeof(RadioButton), new(string.Empty));

    /// <summary>The space reserved for the selection indicator.</summary>
    private const double IndicatorSpace = 20;

    /// <summary>Initializes the default option text and indicator brushes.</summary>
    static RadioButton()
    {
        DefaultControlStyle.Register(typeof(RadioButton), Brushes.Black, Brushes.White);
    }

    /// <summary>Gets or sets the named group; an empty name groups immediate siblings.</summary>
    public string GroupName { get => (string?)GetValue(GroupNameProperty) ?? string.Empty; set => SetValue(GroupNameProperty, value); }

    /// <summary>Selects the option without deselecting it on repeated activation.</summary>
    protected internal override void OnToggle() => SetCurrentValue(IsCheckedProperty, true);

    /// <summary>Creates the automation peer for this radio button.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.RadioButtonAutomationPeer(this);

    /// <summary>Unchecks peers before notifying checked handlers.</summary>
    /// <param name="e">The checked event.</param>
    protected override void OnChecked(RoutedEventArgs e)
    {
        UpdateGroup();
        base.OnChecked(e);
    }

    /// <summary>Measures content beside the selection indicator.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        var content = base.MeasureOverride(new(Math.Max(0, constraint.Width - IndicatorSpace), constraint.Height));
        return new(content.Width + IndicatorSpace, Math.Max(IndicatorSpace, content.Height));
    }

    /// <summary>Arranges content beside the selection indicator.</summary>
    /// <param name="arrangeBounds">The assigned space.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            return base.ArrangeOverride(arrangeBounds);
        }

        foreach (var visual in VisualChildren)
        {
            if (visual is UIElement child)
            {
                ArrangeDefaultContent(child, new(IndicatorSpace, 0, Math.Max(0, arrangeBounds.Width - IndicatorSpace), arrangeBounds.Height));
            }
        }

        return arrangeBounds;
    }

    /// <summary>Draws a round selection indicator.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        const double IndicatorInset = 3;
        const double IndicatorSize = 14;
        const double IndicatorRadius = 7;
        const double MarkInset = 7;
        const double MarkSize = 6;
        const double MarkRadius = 3;
        var indicatorBrush = ToggleIndicatorPalette.Select(Foreground, Background);
        drawingContext.DrawRoundedRectangle(Background, new(indicatorBrush, 1), new(IndicatorInset, IndicatorInset, IndicatorSize, IndicatorSize), IndicatorRadius, IndicatorRadius);
        if (IsChecked != true)
        {
            return;
        }

        drawingContext.DrawRoundedRectangle(indicatorBrush, null, new(MarkInset, MarkInset, MarkSize, MarkSize), MarkRadius, MarkRadius);
    }

    /// <summary>Reconciles a selected button when its named group changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != GroupNameProperty || IsChecked != true)
        {
            return;
        }

        UpdateGroup();
    }

    /// <summary>Reconciles preselected options after attachment to a group.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        if (IsChecked != true)
        {
            return;
        }

        UpdateGroup();
    }

    /// <summary>Unchecks options sharing the current portable group scope.</summary>
    private void UpdateGroup()
    {
        if (VisualParent is null)
        {
            return;
        }

        // The portable tree currently exposes visual parents; logical parent support is pending.
        if (GroupName.Length == 0)
        {
            foreach (var sibling in VisualParent.VisualChildren)
            {
                if (sibling is RadioButton { GroupName.Length: 0, IsChecked: true } peer && !ReferenceEquals(peer, this))
                {
                    peer.SetCurrentValue(IsCheckedProperty, false);
                }
            }

            return;
        }

        Visual scope = this;
        while (scope is not Window && scope.VisualParent is { } parent)
        {
            scope = parent;
        }

        UncheckNamedPeers(scope);
    }

    /// <summary>Visits named peers within one window, preserving nested window boundaries.</summary>
    /// <param name="visual">The current visual.</param>
    private void UncheckNamedPeers(Visual visual)
    {
        if (visual is RadioButton { IsChecked: true } peer && !ReferenceEquals(peer, this) && string.Equals(peer.GroupName, GroupName, StringComparison.Ordinal))
        {
            peer.SetCurrentValue(IsCheckedProperty, false);
        }

        foreach (var child in visual.VisualChildren)
        {
            if (child is not Window)
            {
                UncheckNamedPeers(child);
            }
        }
    }
}
