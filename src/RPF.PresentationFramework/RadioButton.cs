// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Selects one option among buttons sharing a parent or named window group.</summary>
public partial class RadioButton : Primitives.ToggleButton
{
    /// <summary>Identifies the optional named group.</summary>
    public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(nameof(GroupName), typeof(string), typeof(RadioButton), new(string.Empty));

    /// <summary>Selects the theme style of the radio button by its type, as WPF does.</summary>
    static RadioButton() => DefaultStyleKeyProperty.OverrideMetadata(typeof(RadioButton), new FrameworkPropertyMetadata(typeof(RadioButton)));

    /// <summary>Gets or sets the named group; an empty name groups immediate siblings.</summary>
    [DefaultValue("")]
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
        if (ParentVisual is null)
        {
            return;
        }

        // The portable tree currently exposes visual parents; logical parent support is pending.
        if (GroupName.Length == 0)
        {
            foreach (var sibling in ParentVisual.VisualChildren)
            {
                if (sibling is RadioButton { GroupName.Length: 0, IsChecked: true } peer && !ReferenceEquals(peer, this))
                {
                    peer.SetCurrentValue(IsCheckedProperty, false);
                }
            }

            return;
        }

        Visual scope = this;
        while (scope is not Window && scope.ParentVisual is { } parent)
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
