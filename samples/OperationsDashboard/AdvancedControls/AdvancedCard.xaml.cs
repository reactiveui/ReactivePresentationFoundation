// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace AdvancedUserControlLab;

/// <summary>A reusable control that exercises the WPF dependency-property and routed-event contracts.</summary>
public partial class AdvancedCard : UserControl
{
    /// <summary>Identifies the heading dependency property.</summary>
    public static readonly DependencyProperty HeadingProperty = DependencyProperty.Register(
        nameof(Heading),
        typeof(string),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata("Advanced card", OnPublicPropertyChanged));

    /// <summary>Identifies the detail dependency property.</summary>
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(
        nameof(Detail),
        typeof(string),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata(string.Empty, OnPublicPropertyChanged));

    /// <summary>Identifies the accent dependency property.</summary>
    public static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        nameof(Accent),
        typeof(Brush),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata(Brushes.SteelBlue, OnPublicPropertyChanged));

    /// <summary>Identifies the validated and coerced progress dependency property.</summary>
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress),
        typeof(double),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata(0D, OnPublicPropertyChanged, static (_, value) => Math.Clamp((double)value, 0D, ProgressMaximum)),
        IsFiniteProgress);

    /// <summary>Identifies the read-only revision dependency property.</summary>
    public static readonly DependencyProperty RevisionProperty;

    /// <summary>Identifies the inherited attached scope property.</summary>
    public static readonly DependencyProperty ScopeLabelProperty = DependencyProperty.RegisterAttached(
        "ScopeLabel",
        typeof(string),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata("unscoped", FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the tunnelling action event.</summary>
    public static readonly RoutedEvent PreviewActionRequestedEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewActionRequested),
        RoutingStrategy.Tunnel,
        typeof(RoutedEventHandler),
        typeof(AdvancedCard));

    /// <summary>Identifies the bubbling action event.</summary>
    public static readonly RoutedEvent ActionRequestedEvent = EventManager.RegisterRoutedEvent(
        nameof(ActionRequested),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(AdvancedCard));

    /// <summary>The upper progress boundary.</summary>
    private const double ProgressMaximum = 100D;

    /// <summary>The comparison tolerance for rendered progress.</summary>
    private const double ProgressTolerance = 0.001D;

    /// <summary>Authorizes writes to the read-only revision dependency property.</summary>
    private static readonly DependencyPropertyKey RevisionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Revision),
        typeof(int),
        typeof(AdvancedCard),
        new FrameworkPropertyMetadata(0));

    /// <summary>Publishes the read-only property identity after its authorization key is created.</summary>
    static AdvancedCard() => RevisionProperty = RevisionPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="AdvancedCard"/> class.</summary>
    public AdvancedCard()
    {
        InitializeComponent();
        AddHandler(PreviewActionRequestedEvent, new RoutedEventHandler(OnLocalPreview));
        AddHandler(ActionRequestedEvent, new RoutedEventHandler(OnLocalBubble));
    }

    /// <summary>Occurs on the tunnelling action route.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "The canonical WPF routed-event contract requires RoutedEventHandler.")]
    public event RoutedEventHandler PreviewActionRequested
    {
        add => AddHandler(PreviewActionRequestedEvent, value);
        remove => RemoveHandler(PreviewActionRequestedEvent, value);
    }

    /// <summary>Occurs on the bubbling action route.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "The canonical WPF routed-event contract requires RoutedEventHandler.")]
    public event RoutedEventHandler ActionRequested
    {
        add => AddHandler(ActionRequestedEvent, value);
        remove => RemoveHandler(ActionRequestedEvent, value);
    }

    /// <summary>Gets or sets the card heading.</summary>
    public string Heading { get => (string)GetValue(HeadingProperty); set => SetValue(HeadingProperty, value); }

    /// <summary>Gets or sets the card detail.</summary>
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }

    /// <summary>Gets or sets the card accent.</summary>
    public Brush Accent { get => (Brush)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }

    /// <summary>Gets or sets progress after validation and coercion.</summary>
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    /// <summary>Gets the count of effective public-property changes.</summary>
    public int Revision => (int)GetValue(RevisionProperty);

    /// <summary>Gets the number of local preview callbacks.</summary>
    public int LocalPreviewCount { get; private set; }

    /// <summary>Gets the number of local bubble callbacks.</summary>
    public int LocalBubbleCount { get; private set; }

    /// <summary>Gets the inherited scope value.</summary>
    /// <param name="element">The element whose value is read.</param>
    /// <returns>The effective scope label.</returns>
    public static string GetScopeLabel(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(ScopeLabelProperty);
    }

    /// <summary>Sets the inherited scope value.</summary>
    /// <param name="element">The element whose value is written.</param>
    /// <param name="value">The scope label.</param>
    public static void SetScopeLabel(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ScopeLabelProperty, value);
    }

    /// <summary>Sets the current progress value without replacing an installed binding.</summary>
    /// <param name="value">The proposed progress.</param>
    public void SetCurrentProgress(double value) => SetCurrentValue(ProgressProperty, value);

    /// <summary>Raises the paired tunnel and bubble events.</summary>
    public void RequestAction()
    {
        RaiseEvent(new(PreviewActionRequestedEvent, this));
        RaiseEvent(new(ActionRequestedEvent, this));
    }

    /// <summary>Checks the visual, property, binding, resource, namescope, and inheritance contracts.</summary>
    /// <param name="heading">The expected heading.</param>
    /// <param name="detail">The expected detail.</param>
    /// <param name="progress">The expected progress.</param>
    /// <param name="scope">The expected inherited scope.</param>
    /// <returns>Whether every contract matches.</returns>
    public bool VerifyContract(string heading, string detail, double progress, string scope) =>
        HeadingText.Text == heading && DetailText.Text == detail &&
        Math.Abs(ProgressMeter.Value - progress) < ProgressTolerance && Math.Abs(Progress - progress) < ProgressTolerance &&
        Revision > 0 && RevisionText.Text == Revision.ToString(System.Globalization.CultureInfo.InvariantCulture) &&
        GetScopeLabel(ScopeText) == scope && ReferenceEquals(FindName(nameof(HeadingText)), HeadingText) &&
        ReferenceEquals(HeadingText.Foreground, Resources["CardTextBrush"]) &&
        BindingOperations.GetBindingExpression(this, ProgressProperty) is not null;

    /// <summary>Describes the observable control contract for parity diagnostics.</summary>
    /// <returns>A stable diagnostic string.</returns>
    public string DescribeContract() => string.Join(",", new[]
    {
        $"heading={HeadingText.Text}",
        $"detail={DetailText.Text}",
        $"progress={Progress.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        $"meter={ProgressMeter.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        $"revision={Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        $"revisionText={RevisionText.Text}",
        $"scope={GetScopeLabel(ScopeText)}",
        $"binding={BindingOperations.GetBindingExpression(this, ProgressProperty) is not null}",
    });

    /// <summary>Accepts finite base values before coercion.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is finite.</returns>
    private static bool IsFiniteProgress(object value) => value is double number && !double.IsNaN(number) && !double.IsInfinity(number);

    /// <summary>Advances the read-only revision when a public dependency property changes effectively.</summary>
    /// <param name="owner">The card that changed.</param>
    /// <param name="args">The property change.</param>
    private static void OnPublicPropertyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var card = (AdvancedCard)owner;
        card.SetValue(RevisionPropertyKey, card.Revision + 1);
    }

    /// <summary>Raises both routed events from the visible action.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The click event.</param>
    private void OnActionClick(object sender, RoutedEventArgs args) => RequestAction();

    /// <summary>Records the source-stage preview callback.</summary>
    /// <param name="sender">The source card.</param>
    /// <param name="args">The routed event.</param>
    private void OnLocalPreview(object sender, RoutedEventArgs args) => LocalPreviewCount++;

    /// <summary>Records and handles the source-stage bubble callback.</summary>
    /// <param name="sender">The source card.</param>
    /// <param name="args">The routed event.</param>
    private void OnLocalBubble(object sender, RoutedEventArgs args)
    {
        LocalBubbleCount++;
        args.Handled = true;
    }
}
